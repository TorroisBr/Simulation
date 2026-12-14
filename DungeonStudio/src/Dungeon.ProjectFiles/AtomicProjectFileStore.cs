using System.Collections.Concurrent;
using System.IO;
using Dungeon.Core;

namespace Dungeon.ProjectFiles;

public static class AtomicProjectFileStore
{
    private static readonly ConcurrentDictionary<string, object> DestinationLocks = new(StringComparer.OrdinalIgnoreCase);

    public static OperationResult<string> Save(string destination, byte[] canonicalBytes, string? expectedDiskDigest,
        bool explicitOverwrite, ProjectJsonCodec codec)
        => SaveCore(destination, canonicalBytes, expectedDiskDigest, explicitOverwrite, codec, null, authoring: false);

    /// <summary>Saves Studio authoring bytes, including only explicitly versioned schema-5 Drafts.</summary>
    public static OperationResult<string> SaveAuthoring(string destination, byte[] canonicalBytes, string? expectedDiskDigest,
        bool explicitOverwrite, ProjectJsonCodec codec)
        => SaveCore(destination, canonicalBytes, expectedDiskDigest, explicitOverwrite, codec, null, authoring: true);

    internal static OperationResult<string> SaveWithFailureInjection(string destination, byte[] canonicalBytes,
        string? expectedDiskDigest, bool explicitOverwrite, ProjectJsonCodec codec,
        Action<AtomicSaveFailurePoint, string, string> injectFailure)
        => SaveCore(destination, canonicalBytes, expectedDiskDigest, explicitOverwrite, codec,
            injectFailure ?? throw new ArgumentNullException(nameof(injectFailure)), authoring: false);

    private static OperationResult<string> SaveCore(string destination, byte[] canonicalBytes, string? expectedDiskDigest,
        bool explicitOverwrite, ProjectJsonCodec codec, Action<AtomicSaveFailurePoint, string, string>? injectFailure,
        bool authoring)
    {
        string? temporary = null;
        var committed = false;
        try
        {
            if (canonicalBytes.Length > DocumentLimits.MaxProjectBytes)
                return OperationResult<string>.Fail(new Diagnostic("save.size", "", "Project exceeds the 4 MiB limit."));
            var fullPath = Path.GetFullPath(destination);
            var directory = Path.GetDirectoryName(fullPath) ?? throw new IOException("Destination has no parent directory.");
            Directory.CreateDirectory(directory);
            lock (DestinationLocks.GetOrAdd(fullPath, _ => new object()))
            {
                var exists = File.Exists(fullPath);
                if (expectedDiskDigest != null)
                {
                    if (!exists) return OperationResult<string>.Fail(new Diagnostic("save.external-delete", fullPath, "The saved project was removed from disk."));
                    var currentDigest = DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(ReadCapped(fullPath)));
                    if (!string.Equals(currentDigest, expectedDiskDigest, StringComparison.Ordinal))
                        return OperationResult<string>.Fail(new Diagnostic("save.external-change", fullPath, "The file changed outside Dungeon Studio. Use Save As or reopen it."));
                }
                else if (exists && !explicitOverwrite)
                {
                    return OperationResult<string>.Fail(new Diagnostic("save.exists", fullPath, "Destination already exists and was not explicitly selected for overwrite."));
                }

                temporary = Path.Combine(directory, "." + Path.GetFileName(fullPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024, FileOptions.WriteThrough))
                {
                    injectFailure?.Invoke(AtomicSaveFailurePoint.Write, temporary, fullPath);
                    stream.Write(canonicalBytes, 0, canonicalBytes.Length);
                    injectFailure?.Invoke(AtomicSaveFailurePoint.Flush, temporary, fullPath);
                    stream.Flush(true);
                }
                injectFailure?.Invoke(AtomicSaveFailurePoint.Verification, temporary, fullPath);
                var tempBytes = ReadCapped(temporary);
                var parsed = authoring ? codec.ReadForAuthoring(tempBytes) : codec.ReadAndValidate(tempBytes);
                var roundTrip = parsed.Success && parsed.Value != null
                    ? authoring ? codec.WriteAuthoringDocument(parsed.Value) : codec.WriteCanonical(parsed.Value)
                    : Array.Empty<byte>();
                if (!parsed.Success || parsed.Value == null || !roundTrip.SequenceEqual(canonicalBytes))
                    return OperationResult<string>.Fail(new Diagnostic("save.verify", fullPath, "Temporary project failed read/validate/canonical-byte verification."));

                injectFailure?.Invoke(AtomicSaveFailurePoint.Replacement, temporary, fullPath);
                if (File.Exists(fullPath))
                {
                    if (!explicitOverwrite && expectedDiskDigest == null)
                        return OperationResult<string>.Fail(new Diagnostic("save.race", fullPath, "Destination appeared before the save commit."));
                    File.Replace(temporary, fullPath, null, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(temporary, fullPath);
                }
                committed = true;
                temporary = null;
                return OperationResult<string>.Ok(DeterministicEncoding.Hex(DeterministicEncoding.HashRaw(canonicalBytes)));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException or NotSupportedException)
        {
            return OperationResult<string>.Fail(new Diagnostic(committed ? "save.committed-notification" : "save.io", destination, ex.Message));
        }
        finally
        {
            if (temporary != null && File.Exists(temporary))
            {
                try { File.Delete(temporary); } catch { /* Save result describes the commit boundary; cleanup is best-effort. */ }
            }
        }
    }

    public static byte[] ReadCapped(string path)
    {
        var info = new FileInfo(path);
        if (!info.Exists) throw new FileNotFoundException("Project file was not found.", path);
        if (info.Length > DocumentLimits.MaxProjectBytes) throw new InvalidDataException("Project exceeds the 4 MiB limit.");
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length > DocumentLimits.MaxProjectBytes) throw new InvalidDataException("Project exceeds the 4 MiB limit.");
        return bytes;
    }
}

internal enum AtomicSaveFailurePoint
{
    Write,
    Flush,
    Verification,
    Replacement
}
