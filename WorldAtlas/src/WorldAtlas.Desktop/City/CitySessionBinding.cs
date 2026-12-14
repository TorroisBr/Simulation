using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using City.Core;

namespace WorldAtlas.Desktop.City;

internal enum CityBindingWriteMode
{
    Link,
    Relink
}

internal sealed record CityBindingKey(string WorldId, string RunId, string CityId);

internal sealed record CityLiveContext(CityBindingKey Key, string? P8LocationId);

internal sealed record CityDocumentBinding(
    string CityId,
    string DocumentType,
    int SchemaVersion,
    string DocumentId,
    string CanonicalResultSha256,
    string SourcePath,
    string SourceInputSha256);

internal sealed record CityDocumentAssociation(string WorldId, string RunId, string CityId, string? P8LocationId)
{
    public bool IsUnplaced => P8LocationId is null;
}

internal sealed record CityBindingOperationResult(
    CityViewerSnapshot Snapshot,
    CityDocumentBinding Binding,
    CityDocumentAssociation Association);

internal sealed class CitySessionBindingException(string code, string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public string Code { get; } = code;
}

internal sealed class CitySessionBindingStore
{
    private const string ManifestSchema = "world-atlas.city-session-binding-manifest";
    private const int ManifestVersion = 1;
    private const string CityDocumentType = "city-document/v1";
    private static readonly string[] ManifestProperties = ["schema", "version", "worldId", "runId", "bindings"];
    private static readonly string[] BindingProperties =
    [
        "cityId", "documentType", "schemaVersion", "documentId", "canonicalResultSha256", "sourcePath", "sourceInputSha256"
    ];

    private readonly string _rootDirectory;
    private readonly ICityBindingAtomicWriter _writer;
    private readonly object _gate = new();

    public CitySessionBindingStore(string rootDirectory, ICityBindingAtomicWriter? writer = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        _rootDirectory = Path.GetFullPath(rootDirectory);
        _writer = writer ?? new AtomicCityBindingWriter();
    }

    public static CitySessionBindingStore CreateDefault()
    {
        var localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localApplicationData))
        {
            throw new InvalidOperationException("The local application data directory is unavailable.");
        }

        return new CitySessionBindingStore(Path.Combine(localApplicationData, "WorldAtlas", "session-city-bindings"));
    }

    public CityDocumentBinding? Find(CityBindingKey key)
    {
        ValidateKey(key);
        lock (_gate)
        {
            var bindings = ReadManifest(key);
            return bindings.SingleOrDefault(binding => StringComparer.Ordinal.Equals(binding.CityId, key.CityId));
        }
    }

    public CityDocumentBinding Link(CityBindingKey key, CityViewerSnapshot snapshot, string sourcePath) =>
        Apply(CityBindingWriteMode.Link, key, snapshot, sourcePath);

    public CityDocumentBinding Relink(CityBindingKey key, CityViewerSnapshot snapshot, string sourcePath) =>
        Apply(CityBindingWriteMode.Relink, key, snapshot, sourcePath);

    private CityDocumentBinding Apply(CityBindingWriteMode mode, CityBindingKey key, CityViewerSnapshot snapshot, string sourcePath)
    {
        ValidateKey(key);
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);

        if (string.IsNullOrWhiteSpace(snapshot.Document.DocumentId) ||
            string.IsNullOrWhiteSpace(snapshot.ResultSha256) ||
            string.IsNullOrWhiteSpace(snapshot.InputSha256))
        {
            throw new CitySessionBindingException("city.binding.document-incomplete", "The validated City document identity is incomplete.");
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(sourcePath);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            throw new CitySessionBindingException("city.binding.path-invalid", "The selected City document path is invalid.", exception);
        }

        if (!Path.IsPathFullyQualified(fullPath) || !CityDocumentReader.SupportsPath(fullPath))
        {
            throw new CitySessionBindingException("city.binding.path-invalid", "The selected City document path is not a supported local City file.");
        }

        var next = new CityDocumentBinding(
            key.CityId,
            CityDocumentType,
            CityContract.SchemaVersion,
            snapshot.Document.DocumentId,
            NormalizeSha256(snapshot.ResultSha256, "result"),
            fullPath,
            NormalizeSha256(snapshot.InputSha256, "input"));

        lock (_gate)
        {
            var existing = ReadManifest(key);
            var index = existing.FindIndex(binding => StringComparer.Ordinal.Equals(binding.CityId, key.CityId));
            if (mode == CityBindingWriteMode.Link && index >= 0)
            {
                throw new CitySessionBindingException("city.binding.already-linked", "This live City already has a primary document. Use Relink to replace it.");
            }

            if (mode == CityBindingWriteMode.Relink && index < 0)
            {
                throw new CitySessionBindingException("city.binding.not-linked", "This live City has no primary document to relink.");
            }

            if (index >= 0)
            {
                existing[index] = next;
            }
            else
            {
                existing.Add(next);
            }

            try
            {
                _writer.WriteAtomically(GetManifestPath(key), Serialize(key, existing));
            }
            catch (CitySessionBindingException)
            {
                throw;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
            {
                throw new CitySessionBindingException("city.binding.commit-failed", "The City document binding could not be committed; the previous manifest remains in place.", exception);
            }
        }

        return next;
    }

    private List<CityDocumentBinding> ReadManifest(CityBindingKey key)
    {
        var path = GetManifestPath(key);
        if (!File.Exists(path))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllBytes(path), new JsonDocumentOptions { MaxDepth = 16 });
            var root = document.RootElement;
            RequireExactObject(root, ManifestProperties, "manifest");
            if (ReadString(root, "schema") != ManifestSchema || ReadInt32(root, "version") != ManifestVersion)
            {
                throw InvalidManifest("The City binding manifest version is unsupported.");
            }

            if (!StringComparer.Ordinal.Equals(ReadString(root, "worldId"), key.WorldId) ||
                !StringComparer.Ordinal.Equals(ReadString(root, "runId"), key.RunId))
            {
                throw InvalidManifest("The City binding manifest belongs to another world or Host run.");
            }

            var rowsElement = root.GetProperty("bindings");
            if (rowsElement.ValueKind != JsonValueKind.Array)
            {
                throw InvalidManifest("The City binding rows are invalid.");
            }

            var rows = new List<CityDocumentBinding>();
            var cityIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (var row in rowsElement.EnumerateArray())
            {
                RequireExactObject(row, BindingProperties, "binding");
                var cityId = ReadString(row, "cityId");
                if (!cityIds.Add(cityId))
                {
                    throw InvalidManifest("The manifest contains duplicate primary bindings for one City.");
                }

                var documentType = ReadString(row, "documentType");
                var schemaVersion = ReadInt32(row, "schemaVersion");
                var documentId = ReadString(row, "documentId");
                var canonicalDigest = ReadSha256(row, "canonicalResultSha256");
                var sourcePath = ReadString(row, "sourcePath");
                var inputDigest = ReadSha256(row, "sourceInputSha256");
                if (documentType != CityDocumentType || schemaVersion != CityContract.SchemaVersion ||
                    string.IsNullOrWhiteSpace(documentId) || !Path.IsPathFullyQualified(sourcePath) ||
                    !CityDocumentReader.SupportsPath(sourcePath))
                {
                    throw InvalidManifest("A City binding row contains an unsupported document identity or locator.");
                }

                rows.Add(new CityDocumentBinding(cityId, documentType, schemaVersion, documentId,
                    canonicalDigest, sourcePath, inputDigest));
            }

            return rows;
        }
        catch (CitySessionBindingException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException or FormatException)
        {
            throw new CitySessionBindingException("city.binding.manifest-invalid", "The current session binding manifest is unreadable or invalid.", exception);
        }
    }

    private string GetManifestPath(CityBindingKey key)
    {
        var sessionBytes = Encoding.UTF8.GetBytes(key.WorldId + "\0" + key.RunId);
        var sessionKey = Convert.ToHexString(SHA256.HashData(sessionBytes)).ToLowerInvariant();
        return Path.Combine(_rootDirectory, sessionKey + ".json");
    }

    private static byte[] Serialize(CityBindingKey key, IEnumerable<CityDocumentBinding> bindings)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("schema", ManifestSchema);
            writer.WriteNumber("version", ManifestVersion);
            writer.WriteString("worldId", key.WorldId);
            writer.WriteString("runId", key.RunId);
            writer.WriteStartArray("bindings");
            foreach (var binding in bindings.OrderBy(item => item.CityId, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("cityId", binding.CityId);
                writer.WriteString("documentType", binding.DocumentType);
                writer.WriteNumber("schemaVersion", binding.SchemaVersion);
                writer.WriteString("documentId", binding.DocumentId);
                writer.WriteString("canonicalResultSha256", binding.CanonicalResultSha256);
                writer.WriteString("sourcePath", binding.SourcePath);
                writer.WriteString("sourceInputSha256", binding.SourceInputSha256);
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static void RequireExactObject(JsonElement value, IReadOnlyCollection<string> expected, string label)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw InvalidManifest($"The {label} object is invalid.");
        }

        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            if (!expected.Contains(property.Name, StringComparer.Ordinal) || !found.Add(property.Name))
            {
                throw InvalidManifest($"The {label} object contains an unknown or duplicate property.");
            }
        }

        if (found.Count != expected.Count)
        {
            throw InvalidManifest($"The {label} object is incomplete.");
        }
    }

    private static string ReadString(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String ||
            string.IsNullOrWhiteSpace(value.GetString()))
        {
            throw InvalidManifest($"The {name} field is invalid.");
        }

        return value.GetString()!;
    }

    private static int ReadInt32(JsonElement parent, string name)
    {
        if (!parent.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
        {
            throw InvalidManifest($"The {name} field is invalid.");
        }

        return number;
    }

    private static string ReadSha256(JsonElement parent, string name)
    {
        var value = ReadString(parent, name);
        if (value.Length != 64 || value.Any(character => !Uri.IsHexDigit(character)) || value != value.ToLowerInvariant())
        {
            throw InvalidManifest($"The {name} field is invalid.");
        }

        return value;
    }

    private static string NormalizeSha256(string value, string name)
    {
        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length != 64 || normalized.Any(character => !Uri.IsHexDigit(character)))
        {
            throw new CitySessionBindingException("city.binding.digest-invalid", $"The City document {name} digest is invalid.");
        }

        return normalized;
    }

    private static void ValidateKey(CityBindingKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (string.IsNullOrWhiteSpace(key.WorldId) || string.IsNullOrWhiteSpace(key.RunId) || string.IsNullOrWhiteSpace(key.CityId))
        {
            throw new CitySessionBindingException("city.binding.key-invalid", "The live City identity is incomplete.");
        }
    }

    private static CitySessionBindingException InvalidManifest(string message) =>
        new("city.binding.manifest-invalid", message);
}

internal interface ICityBindingAtomicWriter
{
    void WriteAtomically(string path, byte[] contents);
}

internal sealed class AtomicCityBindingWriter : ICityBindingAtomicWriter
{
    public void WriteAtomically(string path, byte[] contents)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new IOException("The manifest directory is unavailable.");
        Directory.CreateDirectory(directory);
        var temporaryPath = Path.Combine(directory, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                       4096, FileOptions.WriteThrough))
            {
                stream.Write(contents);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}