using System.Globalization;
using System.Security;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using City.Core;

namespace City.ProjectFiles;

public sealed class CityCodecResult
{
    private CityCodecResult(CityDocument? document, byte[]? bytes, string? resultSha256, CityDiagnostic? error)
    {
        Document = document;
        Bytes = bytes is null ? null : (byte[])bytes.Clone();
        ResultSha256 = resultSha256;
        Error = error;
    }

    public CityDocument? Document { get; }
    public byte[]? Bytes { get; }
    public string? ResultSha256 { get; }
    public CityDiagnostic? Error { get; }
    public bool Succeeded => Error is null && (Document is not null || Bytes is not null);

    internal static CityCodecResult FromDocument(CityDocument document, string resultSha256) => new(document, null, resultSha256, null);
    internal static CityCodecResult FromBytes(byte[] bytes, string resultSha256) => new(null, bytes, resultSha256, null);
    internal static CityCodecResult Failure(string code, string pointer, string message) =>
        new(null, null, null, new CityDiagnostic(code, pointer, message));
}

public sealed class CitySaveResult
{
    internal CitySaveResult(bool committed, CityDiagnostic? error)
    {
        Committed = committed;
        Error = error;
    }

    public bool Committed { get; }
    public CityDiagnostic? Error { get; }
    public bool Succeeded => Committed && Error is null;
}

/// <summary>Strict reader and canonical writer for the closed City project v1 schema.</summary>
public static class CityProjectCodec
{
    private static readonly JsonDocumentOptions ParseOptions = new()
    {
        AllowTrailingCommas = false,
        CommentHandling = JsonCommentHandling.Disallow,
        MaxDepth = CityContract.MaximumJsonDepth
    };

    private static readonly JsonWriterOptions WriterOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Indented = false,
        SkipValidation = false
    };

    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public static CityCodecResult TryEncode(CityDocument? document)
    {
        var validation = CityValidator.Validate(document);
        if (!validation.Succeeded)
        {
            return CityCodecResult.Failure(validation.Error!.Code, validation.Error.Pointer, validation.Error.Message);
        }

        var cityBytes = SerializeCity(document!);
        var resultDigest = CityContract.Sha256Hex(cityBytes);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("format", CityContract.Format);
            writer.WriteNumber("schemaVersion", CityContract.SchemaVersion);
            writer.WriteString("resultSha256", resultDigest);
            writer.WritePropertyName("city");
            writer.WriteRawValue(cityBytes, skipInputValidation: false);
            writer.WriteEndObject();
        }

        stream.WriteByte((byte)'\n');
        return CityCodecResult.FromBytes(stream.ToArray(), resultDigest);
    }

    public static CityCodecResult TryDecode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > CityContract.MaximumFileBytes)
        {
            return CityCodecResult.Failure("city.file-too-large", "/", "The City project exceeds the 65,536-byte file limit.");
        }

        string json;
        try
        {
            json = StrictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return CityCodecResult.Failure("city.invalid-json", "/", "The City project is not valid UTF-8.");
        }

        try
        {
            using var parsed = JsonDocument.Parse(json, ParseOptions);
            if (HasDuplicateProperty(parsed.RootElement))
            {
                return CityCodecResult.Failure("city.invalid-json", "/", "Duplicate JSON object keys are not accepted.");
            }

            var root = parsed.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return InvalidDocument("/", "The project root must be an object.");
            }

            var formatResult = ReadRequiredString(root, "format", "/format", out var format);
            if (formatResult is not null)
            {
                return formatResult;
            }

            if (!StringComparer.Ordinal.Equals(format, CityContract.Format))
            {
                return CityCodecResult.Failure("city.unsupported-schema", "/format", "The City project format is unsupported.");
            }

            var versionResult = ReadRequiredInt32(root, "schemaVersion", "/schemaVersion", out var version);
            if (versionResult is not null)
            {
                return versionResult;
            }

            if (version != CityContract.SchemaVersion)
            {
                return CityCodecResult.Failure("city.unsupported-schema", "/schemaVersion", "The City project schema version is unsupported.");
            }

            if (!TryGetObject(root, "city", "/city", out var cityElement, out var cityError))
            {
                return cityError!;
            }

            if (!TryGetObject(cityElement, "origin", "/city/origin", out var originElement, out var originObjectError))
            {
                return originObjectError!;
            }

            var generatorIdResult = ReadRequiredString(originElement, "generatorId", "/city/origin/generatorId", out var generatorId);
            if (generatorIdResult is not null)
            {
                return generatorIdResult;
            }

            var generatorVersionResult = ReadRequiredInt32(originElement, "generatorVersion", "/city/origin/generatorVersion", out var generatorVersion);
            if (generatorVersionResult is not null)
            {
                return generatorVersionResult;
            }

            var rulesIdResult = ReadRequiredString(originElement, "rulesId", "/city/origin/rulesId", out var rulesId);
            if (rulesIdResult is not null)
            {
                return rulesIdResult;
            }

            if (!StringComparer.Ordinal.Equals(generatorId, CityContract.GeneratorId) ||
                generatorVersion != CityContract.GeneratorVersion ||
                !StringComparer.Ordinal.Equals(rulesId, CityContract.RulesId))
            {
                return CityCodecResult.Failure("city.unsupported-generator", "/city/origin", "The City generator identity or rules version is unsupported.");
            }

            var resultDigestResult = ReadRequiredString(root, "resultSha256", "/resultSha256", out var resultDigest);
            if (resultDigestResult is not null)
            {
                return resultDigestResult;
            }

            var shapeError = ValidateUnknownProperties(root, new[] { "format", "schemaVersion", "resultSha256", "city" }, string.Empty);
            if (shapeError is not null) return shapeError;

            var documentIdResult = ReadRequiredString(cityElement, "documentId", "/city/documentId", out var documentId);
            if (documentIdResult is not null) return documentIdResult;
            var seedResult = ReadCanonicalSeed(originElement, out var seed);
            if (seedResult is not null) return seedResult;
            var rulesShaResult = ReadRequiredString(originElement, "rulesSha256", "/city/origin/rulesSha256", out var rulesSha);
            if (rulesShaResult is not null) return rulesShaResult;
            var requestShaResult = ReadRequiredString(originElement, "requestSha256", "/city/origin/requestSha256", out var requestSha);
            if (requestShaResult is not null) return requestShaResult;
            shapeError = ValidateUnknownProperties(originElement, new[] { "generatorId", "generatorVersion", "rulesId", "seed", "rulesSha256", "requestSha256" }, "/city/origin");
            if (shapeError is not null) return shapeError;

            if (!TryReadArray<CityIntersection>(cityElement, "intersections", "/city/intersections", ReadIntersection, static item => item.Id, out var intersections, out var arrayError)) return arrayError!;
            if (!TryReadArray<CityStreet>(cityElement, "streets", "/city/streets", ReadStreet, static item => item.Id, out var streets, out arrayError)) return arrayError!;
            if (!TryReadArray<CityBlock>(cityElement, "blocks", "/city/blocks", ReadBlock, static item => item.Id, out var blocks, out arrayError)) return arrayError!;
            if (!TryReadArray<CityLot>(cityElement, "lots", "/city/lots", ReadLot, static item => item.Id, out var lots, out arrayError)) return arrayError!;
            if (!TryReadArray<CityBuilding>(cityElement, "buildings", "/city/buildings", ReadBuilding, static item => item.Id, out var buildings, out arrayError)) return arrayError!;
            shapeError = ValidateUnknownProperties(cityElement, new[] { "documentId", "origin", "intersections", "streets", "blocks", "lots", "buildings" }, "/city");
            if (shapeError is not null) return shapeError;

            var document = new CityDocument(
                documentId,
                new CityOrigin(generatorId, generatorVersion, rulesId, seed, rulesSha, requestSha),
                intersections,
                streets,
                blocks,
                lots,
                buildings);

            var structure = CityValidator.ValidateStructure(document);
            if (!structure.Succeeded) return CityCodecResult.Failure(structure.Error!.Code, structure.Error.Pointer, structure.Error.Message);
            var originDigests = CityValidator.ValidateOriginDigests(document);
            if (!originDigests.Succeeded) return CityCodecResult.Failure(originDigests.Error!.Code, originDigests.Error.Pointer, originDigests.Error.Message);

            var cityBytes = SerializeCity(document);
            if (!StringComparer.Ordinal.Equals(resultDigest, CityContract.Sha256Hex(cityBytes)))
            {
                return CityCodecResult.Failure("city.digest-mismatch", "/resultSha256", "The result digest does not match the canonical City object.");
            }

            var geometry = CityValidator.ValidateGeometry(document);
            if (!geometry.Succeeded) return CityCodecResult.Failure(geometry.Error!.Code, geometry.Error.Pointer, geometry.Error.Message);

            var encoded = TryEncode(document);
            if (!encoded.Succeeded)
            {
                return CityCodecResult.Failure(encoded.Error!.Code, encoded.Error.Pointer, encoded.Error.Message);
            }

            if (!bytes.SequenceEqual(encoded.Bytes))
            {
                return CityCodecResult.Failure("city.noncanonical", "/", "The project bytes are valid JSON but are not the canonical City v1 encoding.");
            }

            return CityCodecResult.FromDocument(document, resultDigest);
        }
        catch (JsonException ex)
        {
            return CityCodecResult.Failure("city.invalid-json", "/", "The project JSON is invalid or exceeds the maximum depth: " + ex.Message);
        }
        catch (FormatException ex)
        {
            return CityCodecResult.Failure("city.invalid-document", "/", "A field has an invalid representation: " + ex.Message);
        }
        catch (OverflowException)
        {
            return CityCodecResult.Failure("city.invalid-document", "/", "An integer field is outside the supported range.");
        }
    }

    public static CityCodecResult TryRead(string path)
    {
        try
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.SequentialScan);
            using var buffer = new MemoryStream();
            var chunk = new byte[4096];
            while (true)
            {
                var remainingWithSentinel = CityContract.MaximumFileBytes + 1 - (int)buffer.Length;
                if (remainingWithSentinel <= 0)
                {
                    return CityCodecResult.Failure("city.file-too-large", "/", "The City project exceeds the 65,536-byte file limit.");
                }

                var read = file.Read(chunk, 0, Math.Min(chunk.Length, remainingWithSentinel));
                if (read == 0) break;
                if (buffer.Length + read > CityContract.MaximumFileBytes)
                {
                    return CityCodecResult.Failure("city.file-too-large", "/", "The City project exceeds the 65,536-byte file limit.");
                }

                buffer.Write(chunk, 0, read);
            }

            return TryDecode(buffer.ToArray());
        }
        catch (Exception ex) when (IsIoException(ex))
        {
            return CityCodecResult.Failure("city.io", "/", "The City project could not be read: " + ex.Message);
        }
    }

    public static CitySaveResult TrySave(string path, CityDocument? document, bool replaceConfirmed)
    {
        var encoded = TryEncode(document);
        if (!encoded.Succeeded)
        {
            return new CitySaveResult(false, encoded.Error);
        }

        string? temporaryPath = null;
        var committed = false;
        try
        {
            var fullPath = Path.GetFullPath(path);
            var directory = Path.GetDirectoryName(fullPath);
            if (string.IsNullOrEmpty(directory))
            {
                throw new IOException("The destination has no parent directory.");
            }

            Directory.CreateDirectory(directory);
            var existsBeforeWrite = File.Exists(fullPath);
            if (existsBeforeWrite && !replaceConfirmed)
            {
                return new CitySaveResult(false, new CityDiagnostic("city.replace-not-confirmed", "/", "Replacing an existing file requires explicit confirmation."));
            }

            temporaryPath = Path.Combine(directory, "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".tmp");
            using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                file.Write(encoded.Bytes!, 0, encoded.Bytes!.Length);
                file.Flush(flushToDisk: true);
            }

            if (existsBeforeWrite)
            {
                File.Replace(temporaryPath, fullPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, fullPath, overwrite: false);
            }

            committed = true;
            temporaryPath = null;
            return new CitySaveResult(true, null);
        }
        catch (Exception ex) when (IsIoException(ex))
        {
            return new CitySaveResult(committed, new CityDiagnostic("city.io", "/", "The City project could not be published: " + ex.Message));
        }
        finally
        {
            if (temporaryPath is not null)
            {
                try { File.Delete(temporaryPath); }
                catch (Exception ex) when (IsIoException(ex)) { }
            }
        }
    }

    internal static byte[] SerializeCity(CityDocument document)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, WriterOptions))
        {
            writer.WriteStartObject();
            writer.WriteString("documentId", document.DocumentId);
            writer.WritePropertyName("origin");
            writer.WriteStartObject();
            writer.WriteString("generatorId", document.Origin!.GeneratorId);
            writer.WriteNumber("generatorVersion", document.Origin.GeneratorVersion);
            writer.WriteString("rulesId", document.Origin.RulesId);
            writer.WriteString("seed", document.Origin.Seed.ToString(CultureInfo.InvariantCulture));
            writer.WriteString("rulesSha256", document.Origin.RulesSha256);
            writer.WriteString("requestSha256", document.Origin.RequestSha256);
            writer.WriteEndObject();
            writer.WritePropertyName("intersections");
            writer.WriteStartArray();
            foreach (var item in document.Intersections.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id);
                writer.WriteNumber("x", item.X);
                writer.WriteNumber("y", item.Y);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("streets");
            writer.WriteStartArray();
            foreach (var item in document.Streets.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id);
                writer.WriteString("fromId", item.FromId);
                writer.WriteString("toId", item.ToId);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("blocks");
            writer.WriteStartArray();
            foreach (var item in document.Blocks.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id);
                WriteRect(writer, item.Rect);
                writer.WriteString("southStreetId", item.SouthStreetId);
                writer.WriteString("northStreetId", item.NorthStreetId);
                writer.WriteString("westStreetId", item.WestStreetId);
                writer.WriteString("eastStreetId", item.EastStreetId);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("lots");
            writer.WriteStartArray();
            foreach (var item in document.Lots.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id);
                writer.WriteString("blockId", item.BlockId);
                writer.WriteString("frontStreetId", item.FrontStreetId);
                WriteRect(writer, item.Rect);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WritePropertyName("buildings");
            writer.WriteStartArray();
            foreach (var item in document.Buildings.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                writer.WriteStartObject();
                writer.WriteString("id", item.Id);
                writer.WriteString("lotId", item.LotId);
                WriteRect(writer, item.Rect);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }

    private static void WriteRect(Utf8JsonWriter writer, CityRect rect)
    {
        writer.WritePropertyName("rect");
        writer.WriteStartArray();
        writer.WriteNumberValue(rect.XMin);
        writer.WriteNumberValue(rect.YMin);
        writer.WriteNumberValue(rect.XMax);
        writer.WriteNumberValue(rect.YMax);
        writer.WriteEndArray();
    }

    private static bool HasDuplicateProperty(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name) || HasDuplicateProperty(property.Value)) return true;
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray()) if (HasDuplicateProperty(item)) return true;
        }

        return false;
    }

    private static CityCodecResult? ValidateUnknownProperties(JsonElement element, string[] expected, string pointer)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (!expected.Contains(property.Name, StringComparer.Ordinal)) return InvalidDocument(pointer + EscapePointer(property.Name), "An unknown field is not allowed by the closed schema.");
        }
        return null;
    }

    private static string EscapePointer(string name) => "/" + name.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);

    private static CityCodecResult? ReadRequiredString(JsonElement parent, string name, string pointer, out string value)
    {
        value = string.Empty;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.String || element.GetString() is null)
        {
            return InvalidDocument(pointer, "A required string field is missing or has the wrong type.");
        }
        value = element.GetString()!;
        return null;
    }

    private static CityCodecResult? ReadRequiredInt32(JsonElement parent, string name, string pointer, out int value)
    {
        value = 0;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.Number || !element.TryGetInt32(out value))
        {
            return InvalidDocument(pointer, "A required 32-bit integer field is missing or has the wrong type.");
        }
        return null;
    }

    private static CityCodecResult? ReadRequiredInt64(JsonElement parent, string name, string pointer, out long value)
    {
        value = 0;
        if (!parent.TryGetProperty(name, out var element) || element.ValueKind != JsonValueKind.Number || !element.TryGetInt64(out value))
        {
            return InvalidDocument(pointer, "A required 64-bit integer field is missing or has the wrong type.");
        }
        return null;
    }

    private static CityCodecResult? ReadCanonicalSeed(JsonElement origin, out long seed)
    {
        seed = 0;
        var error = ReadRequiredString(origin, "seed", "/city/origin/seed", out var text);
        if (error is not null) return error;
        if (!long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out seed) ||
            !StringComparer.Ordinal.Equals(seed.ToString(CultureInfo.InvariantCulture), text))
        {
            return InvalidDocument("/city/origin/seed", "The seed must be a canonical signed decimal Int64 string.");
        }
        return null;
    }

    private static bool TryGetObject(JsonElement parent, string name, string pointer, out JsonElement value, out CityCodecResult? error)
    {
        value = default;
        error = null;
        if (!parent.TryGetProperty(name, out value) || value.ValueKind != JsonValueKind.Object)
        {
            error = InvalidDocument(pointer, "A required object is missing or has the wrong type.");
            return false;
        }
        return true;
    }

    private delegate CityCodecResult? ElementReader<T>(JsonElement element, string pointer, out T value);

    private static bool TryReadArray<T>(JsonElement parent, string name, string pointer, ElementReader<T> reader, Func<T, string?> idSelector, out List<T> values, out CityCodecResult? error)
    {
        values = new List<T>();
        error = null;
        if (!parent.TryGetProperty(name, out var array) || array.ValueKind != JsonValueKind.Array)
        {
            error = InvalidDocument(pointer, "A required array is missing or has the wrong type.");
            return false;
        }

        var entries = new List<(string id, int index, JsonElement element)>();
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Object)
            {
                error = InvalidDocument(pointer + "/" + index.ToString(CultureInfo.InvariantCulture), "An entity must be an object.");
                return false;
            }
            var idError = ReadRequiredString(element, "id", pointer + "/" + index.ToString(CultureInfo.InvariantCulture) + "/id", out var id);
            if (idError is not null)
            {
                error = idError;
                return false;
            }
            entries.Add((id, index, element));
            index++;
        }

        var orderedIds = entries.Select(entry => entry.id).OrderBy(id => id, StringComparer.Ordinal).ToArray();
        for (var i = 1; i < orderedIds.Length; i++)
        {
            if (StringComparer.Ordinal.Equals(orderedIds[i - 1], orderedIds[i]))
            {
                error = InvalidDocument(pointer, "Entity IDs are duplicated.");
                return false;
            }
        }

        foreach (var entry in entries.OrderBy(entry => entry.id, StringComparer.Ordinal))
        {
            var itemError = reader(entry.element, pointer + "/" + entry.index.ToString(CultureInfo.InvariantCulture), out var item);
            if (itemError is not null)
            {
                error = itemError;
                return false;
            }
            values.Add(item);
        }
        values.Sort((left, right) => StringComparer.Ordinal.Compare(idSelector(left), idSelector(right)));
        return true;
    }

    private static CityCodecResult? ReadIntersection(JsonElement element, string pointer, out CityIntersection value)
    {
        value = null!;
        if (element.ValueKind != JsonValueKind.Object) return InvalidDocument(pointer, "An intersection must be an object.");
        var idError = ReadRequiredString(element, "id", pointer + "/id", out var id);
        if (idError is not null) return idError;
        var xError = ReadRequiredInt64(element, "x", pointer + "/x", out var x);
        if (xError is not null) return xError;
        var yError = ReadRequiredInt64(element, "y", pointer + "/y", out var y);
        if (yError is not null) return yError;
        value = new CityIntersection(id, x, y);
        return ValidateUnknownProperties(element, new[] { "id", "x", "y" }, pointer);
    }

    private static CityCodecResult? ReadStreet(JsonElement element, string pointer, out CityStreet value)
    {
        value = null!;
        if (element.ValueKind != JsonValueKind.Object) return InvalidDocument(pointer, "A street must be an object.");
        var idError = ReadRequiredString(element, "id", pointer + "/id", out var id); if (idError is not null) return idError;
        var fromError = ReadRequiredString(element, "fromId", pointer + "/fromId", out var from); if (fromError is not null) return fromError;
        var toError = ReadRequiredString(element, "toId", pointer + "/toId", out var to); if (toError is not null) return toError;
        value = new CityStreet(id, from, to);
        return ValidateUnknownProperties(element, new[] { "id", "fromId", "toId" }, pointer);
    }

    private static CityCodecResult? ReadBlock(JsonElement element, string pointer, out CityBlock value)
    {
        value = null!;
        if (element.ValueKind != JsonValueKind.Object) return InvalidDocument(pointer, "A block must be an object.");
        var idError = ReadRequiredString(element, "id", pointer + "/id", out var id); if (idError is not null) return idError;
        var rectError = ReadRect(element, pointer, out var rect); if (rectError is not null) return rectError;
        var southError = ReadRequiredString(element, "southStreetId", pointer + "/southStreetId", out var south); if (southError is not null) return southError;
        var northError = ReadRequiredString(element, "northStreetId", pointer + "/northStreetId", out var north); if (northError is not null) return northError;
        var westError = ReadRequiredString(element, "westStreetId", pointer + "/westStreetId", out var west); if (westError is not null) return westError;
        var eastError = ReadRequiredString(element, "eastStreetId", pointer + "/eastStreetId", out var east); if (eastError is not null) return eastError;
        value = new CityBlock(id, rect, south, north, west, east);
        return ValidateUnknownProperties(element, new[] { "id", "rect", "southStreetId", "northStreetId", "westStreetId", "eastStreetId" }, pointer);
    }

    private static CityCodecResult? ReadLot(JsonElement element, string pointer, out CityLot value)
    {
        value = null!;
        if (element.ValueKind != JsonValueKind.Object) return InvalidDocument(pointer, "A lot must be an object.");
        var idError = ReadRequiredString(element, "id", pointer + "/id", out var id); if (idError is not null) return idError;
        var blockError = ReadRequiredString(element, "blockId", pointer + "/blockId", out var block); if (blockError is not null) return blockError;
        var frontError = ReadRequiredString(element, "frontStreetId", pointer + "/frontStreetId", out var front); if (frontError is not null) return frontError;
        var rectError = ReadRect(element, pointer, out var rect); if (rectError is not null) return rectError;
        value = new CityLot(id, block, front, rect);
        return ValidateUnknownProperties(element, new[] { "id", "blockId", "frontStreetId", "rect" }, pointer);
    }

    private static CityCodecResult? ReadBuilding(JsonElement element, string pointer, out CityBuilding value)
    {
        value = null!;
        if (element.ValueKind != JsonValueKind.Object) return InvalidDocument(pointer, "A building must be an object.");
        var idError = ReadRequiredString(element, "id", pointer + "/id", out var id); if (idError is not null) return idError;
        var lotError = ReadRequiredString(element, "lotId", pointer + "/lotId", out var lot); if (lotError is not null) return lotError;
        var rectError = ReadRect(element, pointer, out var rect); if (rectError is not null) return rectError;
        value = new CityBuilding(id, lot, rect);
        return ValidateUnknownProperties(element, new[] { "id", "lotId", "rect" }, pointer);
    }

    private static CityCodecResult? ReadRect(JsonElement parent, string pointer, out CityRect rect)
    {
        rect = default;
        if (!parent.TryGetProperty("rect", out var array) || array.ValueKind != JsonValueKind.Array || array.GetArrayLength() != 4)
        {
            return InvalidDocument(pointer + "/rect", "A rectangle must be an array of exactly four integers.");
        }
        var values = new long[4];
        var index = 0;
        foreach (var element in array.EnumerateArray())
        {
            if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt64(out values[index]))
            {
                return InvalidDocument(pointer + "/rect/" + index.ToString(CultureInfo.InvariantCulture), "Rectangle coordinates must be 64-bit integers.");
            }
            index++;
        }
        rect = new CityRect(values[0], values[1], values[2], values[3]);
        return null;
    }

    private static CityCodecResult InvalidDocument(string pointer, string message) =>
        CityCodecResult.Failure("city.invalid-document", pointer, message);

    private static bool IsIoException(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or SecurityException;
}
