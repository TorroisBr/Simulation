using System.Text.Json;

namespace Dungeon.Studio;

internal sealed record RecentProjectEntry(string Path, DateTimeOffset LastActivityUtc)
{
    public string DisplayName
    {
        get
        {
            var fileName = System.IO.Path.GetFileName(Path);
            const string suffix = ".dungeon.json";
            return fileName.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
                ? fileName[..^suffix.Length]
                : System.IO.Path.GetFileNameWithoutExtension(fileName);
        }
    }
}

internal interface IRecentProjectsStore
{
    IReadOnlyList<RecentProjectEntry> Load();
    void RecordSuccessfulActivity(string path);
    void Clear();
}

internal sealed class JsonRecentProjectsStore : IRecentProjectsStore
{
    private const int SchemaVersion = 1;
    private const int MaximumEntries = 10;
    private const int MaximumMetadataBytes = 256 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private readonly string _metadataPath;

    internal JsonRecentProjectsStore() : this(DefaultMetadataPath()) { }
    internal JsonRecentProjectsStore(string metadataPath) => _metadataPath = Path.GetFullPath(metadataPath);

    public IReadOnlyList<RecentProjectEntry> Load()
    {
        try
        {
            if (!File.Exists(_metadataPath)) return Array.Empty<RecentProjectEntry>();
            var info = new FileInfo(_metadataPath);
            if (info.Length <= 0 || info.Length > MaximumMetadataBytes) return Array.Empty<RecentProjectEntry>();
            var metadata = JsonSerializer.Deserialize<RecentProjectsFile>(File.ReadAllBytes(_metadataPath), JsonOptions);
            if (metadata?.SchemaVersion != SchemaVersion || metadata.Entries == null) return Array.Empty<RecentProjectEntry>();
            return Normalize(metadata.Entries);
        }
        catch (Exception exception) when (IsStorageError(exception) || exception is JsonException)
        {
            return Array.Empty<RecentProjectEntry>();
        }
    }

    public void RecordSuccessfulActivity(string path)
    {
        string temporaryPath = string.Empty;
        try
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath)) return;
            var existing = Load();
            var newest = existing.FirstOrDefault()?.LastActivityUtc;
            var activity = DateTimeOffset.UtcNow;
            if (newest.HasValue && activity <= newest.Value) activity = newest.Value.AddTicks(1);
            var entries = new[] { new RecentProjectEntry(fullPath, activity) }
                .Concat(existing.Where(entry => !PathsEqual(entry.Path, fullPath)))
                .Take(MaximumEntries)
                .ToArray();
            var directory = Path.GetDirectoryName(_metadataPath);
            if (string.IsNullOrEmpty(directory)) return;
            Directory.CreateDirectory(directory);
            temporaryPath = _metadataPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllBytes(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(
                new RecentProjectsFile(SchemaVersion, entries), JsonOptions));
            File.Move(temporaryPath, _metadataPath, overwrite: true);
            temporaryPath = string.Empty;
        }
        catch (Exception exception) when (IsStorageError(exception) || exception is JsonException)
        {
            // Recent-project metadata is best-effort and must not fail project open or save.
        }
        finally
        {
            if (temporaryPath.Length > 0)
            {
                try { File.Delete(temporaryPath); }
                catch (Exception exception) when (IsStorageError(exception)) { }
            }
        }
    }

    public void Clear()
    {
        try
        {
            if (File.Exists(_metadataPath)) File.Delete(_metadataPath);
        }
        catch (Exception exception) when (IsStorageError(exception))
        {
            // Recent-project preferences are best-effort and must not affect the open document.
        }
    }

    private static IReadOnlyList<RecentProjectEntry> Normalize(IEnumerable<RecentProjectEntry?> entries)
    {
        var unique = new Dictionary<string, RecentProjectEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            if (entry == null || string.IsNullOrWhiteSpace(entry.Path)) continue;
            try
            {
                var fullPath = Path.GetFullPath(entry.Path);
                if (!File.Exists(fullPath)) continue;
                if (!unique.TryGetValue(fullPath, out var existing) || entry.LastActivityUtc > existing.LastActivityUtc)
                    unique[fullPath] = new RecentProjectEntry(fullPath, entry.LastActivityUtc);
            }
            catch (Exception exception) when (IsStorageError(exception)) { }
        }
        return unique.Values.OrderByDescending(entry => entry.LastActivityUtc)
            .ThenBy(entry => entry.Path, StringComparer.OrdinalIgnoreCase)
            .Take(MaximumEntries)
            .ToArray();
    }

    private static string DefaultMetadataPath()
    {
        var localData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localData))
            localData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local");
        return Path.Combine(localData, "DungeonStudio", "recent-projects.json");
    }

    private static bool PathsEqual(string left, string right) =>
        string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);

    private static bool IsStorageError(Exception exception) => exception is IOException or UnauthorizedAccessException
        or ArgumentException or NotSupportedException or System.Security.SecurityException;

    private sealed record RecentProjectsFile(int SchemaVersion, IReadOnlyList<RecentProjectEntry?>? Entries);
}
