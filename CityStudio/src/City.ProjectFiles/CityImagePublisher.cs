namespace City.ProjectFiles;

internal static class CityImagePublisher
{
    public static void Publish(string path, byte[] png, Func<bool> isCurrent, CityNtfsDirectory source, string baseLeaf, string companionLeaf, Action<Microsoft.Win32.SafeHandles.SafeFileHandle>? remove = null)
    {
        if (!StringComparer.OrdinalIgnoreCase.Equals(Path.GetExtension(path), ".png"))
            throw new IOException("Choose a new PNG file.");
        var full = Path.GetFullPath(path);
        var leaf = Path.GetFileName(full);
        using var directory = new CityNtfsDirectory(Path.GetDirectoryName(full)!);
        if (directory.Identity == source.Identity &&
            (StringComparer.OrdinalIgnoreCase.Equals(leaf, baseLeaf) || StringComparer.OrdinalIgnoreCase.Equals(leaf, companionLeaf)))
            throw new IOException("The City source cannot be an export destination.");
        using (var existing = directory.Open(leaf, CityNtfsDirectory.Read, CityNtfsDirectory.ShareRead))
            if (existing is not null) throw new IOException("The destination exists. Choose a new file.");
        using var staged = directory.Open(".city-image-" + Guid.NewGuid().ToString("N"),
            CityNtfsDirectory.Read | CityNtfsDirectory.Write | CityNtfsDirectory.Delete, CityNtfsDirectory.ShareRead, true)!;
        try
        {
            RandomAccess.Write(staged, png, 0);
            RandomAccess.FlushToDisk(staged);
            var identity = CityNtfsDirectory.Identify(staged);
            if (!isCurrent()) throw new IOException("The City document changed during export.");
            directory.VerifyIdentity();
            directory.Rename(staged, leaf); // never replaces an existing name
            using var named = directory.Open(leaf, CityNtfsDirectory.Read,
                CityNtfsDirectory.ShareRead | CityNtfsDirectory.ShareWrite | CityNtfsDirectory.ShareDelete);
            if (named is null || CityNtfsDirectory.Identify(named) != identity)
                throw new IOException("The published image identity could not be verified.");
        }
        catch (Exception original)
        {
            // The handle identifies only our staged file, including after a rename.
            try { (remove ?? CityNtfsDirectory.Remove)(staged); }
            catch (IOException cleanup) { throw new IOException($"{original.Message} Temporary cleanup failed: {cleanup.Message}", new AggregateException(original, cleanup)); }
            throw;
        }
    }
}
