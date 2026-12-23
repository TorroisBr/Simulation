namespace City.ProjectFiles;

public static class CityImagePublisher
{
    public static void Publish(string path, byte[] png, Func<bool> isCurrent)
    {
        if (!StringComparer.OrdinalIgnoreCase.Equals(Path.GetExtension(path), ".png"))
            throw new IOException("Choose a new PNG file.");
        var full = Path.GetFullPath(path);
        var leaf = Path.GetFileName(full);
        using var directory = new CityNtfsDirectory(Path.GetDirectoryName(full)!);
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
        catch
        {
            // The handle identifies only our staged file, including after a rename.
            CityNtfsDirectory.Remove(staged);
            throw;
        }
    }
}
