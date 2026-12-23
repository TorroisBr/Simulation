using System.Security.Cryptography;
using City.Core;
using Microsoft.Win32.SafeHandles;
using static City.ProjectFiles.CityNtfsDirectory;

namespace City.ProjectFiles;

public sealed class CityBaseValidationException : IOException
{
    public CityBaseValidationException(CityDiagnostic diagnostic) : base(diagnostic.Message) => Diagnostic = diagnostic;
    public CityDiagnostic Diagnostic { get; }
}

public enum CityCompanionSaveOutcome
{
    Saved,
    CleanupPending,
    Rejected,
    RecoveryRequired
}

public sealed class CityCompanionStore : IDisposable
{
    private readonly CityNtfsDirectory directory;
    private readonly string baseLeaf;
    private readonly string companionLeaf;
    private readonly Stamp baseStamp;
    private readonly object gate = new();
    private Stamp? baseline;
    private AuthoringSnapshot? persisted;
    private bool disposed;
    private bool blocked;
    private bool recoveryRequired;

    internal Exception? LastError { get; private set; }

    private readonly record struct Stamp(FileIdentity Identity, string Digest);

    public Guid SessionId { get; } = Guid.NewGuid();
    public CityDocument Base { get; }
    public string ResolvedDirectory => directory.ResolvedPath;
    public CityDiagnostic? CompanionError { get; }
    public bool RecoveryRequired { get { lock (gate) return recoveryRequired; } }
    public AuthoringSnapshot? PersistedRevision { get { lock (gate) return persisted; } }

    public CityCompanionStore(string basePath)
    {
        var full = Path.GetFullPath(basePath);
        baseLeaf = Path.GetFileName(full);
        if (!baseLeaf.EndsWith(".city.json", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("A City project file is required.", nameof(basePath));
        companionLeaf = baseLeaf[..^".json".Length] + ".authoring.json";
        directory = new CityNtfsDirectory(Path.GetDirectoryName(full)!);
        try
        {
            using var baseFile = directory.Open(baseLeaf, Read, ShareRead) ?? throw new FileNotFoundException();
            var bytes = ReadBytes(baseFile, CityContract.MaximumFileBytes);
            var decodedBase = CityProjectCodec.TryDecode(bytes);
            Base = decodedBase.Document ?? throw new CityBaseValidationException(decodedBase.Error!);
            baseStamp = StampBytes(baseFile, bytes);

            try
            {
                recoveryRequired = directory.FindRecovery(RecoveryPrefix).Count != 0;
                if (recoveryRequired) return;
                using var companion = directory.Open(companionLeaf, Read, ShareRead);
                if (companion is null) return;
                var authored = ReadBytes(companion, CityAuthoringCodec.MaximumFileBytes);
                baseline = StampBytes(companion, authored);
                var decoded = CityAuthoringCodec.TryDecode(authored, Base);
                persisted = decoded.Snapshot;
                CompanionError = decoded.Error;
                blocked = persisted is null;
            }
            catch (IOException)
            {
                blocked = true;
                CompanionError = new CityDiagnostic("city.authoring-inaccessible", "/", "The companion could not be safely read.");
            }
        }
        catch
        {
            directory.Dispose();
            throw;
        }
    }

    private string RecoveryPrefix => "." + companionLeaf + ".city2-recovery-";

    public CityCompanionSaveOutcome Save(CitySaveRevision capture) => Save(capture, CityAuthoringCodec.TryEncode);

    internal CityCompanionSaveOutcome Save(CitySaveRevision capture, Func<AuthoringSnapshot?, CityAuthoringCodecResult> encode)
    {

        Stamp? capturedBaseline;

        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (recoveryRequired) return CityCompanionSaveOutcome.RecoveryRequired;
            if (blocked || capture.SessionId != SessionId || !ReferenceEquals(capture.Snapshot.BaseSnapshot, Base) ||
                (persisted is not null && persisted.AuthoringDocumentId != capture.Snapshot.AuthoringDocumentId))
                return CityCompanionSaveOutcome.Rejected;

            capturedBaseline = baseline;
            try
            {
                using var current = directory.Open(companionLeaf, Read, ShareRead);
                if (current is null ? capturedBaseline is not null : ReadStamp(current) != capturedBaseline)
                    return CityCompanionSaveOutcome.Rejected;
            }
            catch (IOException error) { LastError = error; return CityCompanionSaveOutcome.Rejected; }
        }
        var encoded = encode(capture.Snapshot);
        if (!encoded.Succeeded || encoded.Bytes is not { } bytes) return CityCompanionSaveOutcome.Rejected;
        SafeFileHandle staged;
        lock (gate)
        {
            if (disposed || baseline != capturedBaseline || recoveryRequired) return CityCompanionSaveOutcome.Rejected;
            try { staged = directory.Open(".city2-stage-" + Guid.NewGuid().ToString("N"), Read | Write | Delete, ShareRead, create: true)!; }
            catch (IOException error) { LastError = error; return CityCompanionSaveOutcome.Rejected; }
        }
        using (staged)
        {
            var preserveStage = false;
            try
            {
                RandomAccess.Write(staged, bytes, 0);
                RandomAccess.FlushToDisk(staged);
                var expected = StampBytes(staged, bytes);
                lock (gate)
                {
                    if (recoveryRequired) return CityCompanionSaveOutcome.RecoveryRequired;
                    if (disposed || baseline != capturedBaseline) return CityCompanionSaveOutcome.Rejected;
                    var result = Commit(capture.Snapshot, staged, expected);
                    preserveStage = result != CityCompanionSaveOutcome.Rejected;
                    return result;
                }
            }
            catch (IOException error) { LastError = error; return CityCompanionSaveOutcome.Rejected; }
            finally
            {
                if (!preserveStage)
                {
                    try { Remove(staged); }
                    catch (IOException) { /* A unique staged sibling has no authority over the companion. */ }
                }
            }
        }
    }

    private CityCompanionSaveOutcome Commit(AuthoringSnapshot snapshot, SafeFileHandle staged, Stamp expected)
    {
        if (directory.FindRecovery(RecoveryPrefix).Count != 0)
        {
            recoveryRequired = true;
            return CityCompanionSaveOutcome.RecoveryRequired;
        }
        using var baseFile = directory.Open(baseLeaf, Read, ShareRead);
        if (baseFile is null || ReadStamp(baseFile, CityContract.MaximumFileBytes) != baseStamp)
            return CityCompanionSaveOutcome.Rejected;

        using var old = directory.Open(companionLeaf, Read | Delete, ShareRead);
        if (old is null ? baseline is not null : ReadStamp(old) != baseline)
            return CityCompanionSaveOutcome.Rejected;

        var recoveryLeaf = RecoveryPrefix + Guid.NewGuid().ToString("N");
        var oldStamp = baseline;
        bool movedOld = false;
        bool published = false;
        try
        {
            directory.VerifyIdentity();
            if (old is not null)
            {
                Verify(companionLeaf, baseline!.Value, ShareRead | ShareDelete);
                directory.Rename(old, recoveryLeaf);
                movedOld = true;
                Verify(recoveryLeaf, baseline.Value, ShareRead | ShareDelete);
            }

            try
            {
                directory.Rename(staged, companionLeaf);
                published = true;
            }
            catch (IOException) when (movedOld)
            {
                if (!RestoreOld(old!, recoveryLeaf, baseline!.Value))
                    return RequireRecovery();
                movedOld = false;
                return CityCompanionSaveOutcome.Rejected;
            }

            Verify(companionLeaf, expected, ShareRead | ShareWrite | ShareDelete);
            directory.VerifyIdentity();
            baseline = expected;
            persisted = snapshot;

            if (old is not null)
            {
                try
                {
                    Verify(recoveryLeaf, oldStamp!.Value, ShareRead | ShareDelete);
                    Remove(old);
                }
                catch (IOException)
                {
                    recoveryRequired = true;
                    return CityCompanionSaveOutcome.CleanupPending;
                }
            }
            return CityCompanionSaveOutcome.Saved;
        }
        catch (IOException error) when (movedOld || published)
        {
            LastError = error;
            return RequireRecovery();
        }
    }

    private CityCompanionSaveOutcome RequireRecovery()
    {
        recoveryRequired = true;
        return CityCompanionSaveOutcome.RecoveryRequired;
    }

    /// <summary>Restores the sole matching recovery file into a confirmed absent destination.</summary>
    public CityCompanionSaveOutcome RestoreInterruptedSave()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (!recoveryRequired) return CityCompanionSaveOutcome.Rejected;
            try
            {
                using var baseFile = directory.Open(baseLeaf, Read, ShareRead);
                if (baseFile is null || ReadStamp(baseFile, CityContract.MaximumFileBytes) != baseStamp)
                    return CityCompanionSaveOutcome.RecoveryRequired;
                var names = directory.FindRecovery(RecoveryPrefix);
                if (names.Count != 1) return CityCompanionSaveOutcome.RecoveryRequired;
                using var old = directory.Open(names[0], Read | Delete, ShareRead);
                if (old is null) return CityCompanionSaveOutcome.RecoveryRequired;
                var bytes = ReadBytes(old, CityAuthoringCodec.MaximumFileBytes);
                var restored = CityAuthoringCodec.TryDecode(bytes, Base).Snapshot;
                var stamp = StampBytes(old, bytes);
                if (restored is null || (baseline is not null && baseline != stamp) ||
                    !RestoreOld(old, names[0], stamp))
                    return CityCompanionSaveOutcome.RecoveryRequired;
                baseline = stamp;
                persisted ??= restored;
                recoveryRequired = false;
                return CityCompanionSaveOutcome.Saved;
            }
            catch (IOException error) { LastError = error; return CityCompanionSaveOutcome.RecoveryRequired; }
        }
    }

    private bool RestoreOld(SafeFileHandle old, string recoveryLeaf, Stamp expected)
    {
        bool renamed = false;
        try
        {
            using (var destination = directory.Open(companionLeaf, Read, ShareRead))
                if (destination is not null) return false;
            Verify(recoveryLeaf, expected, ShareRead | ShareDelete);
            directory.Rename(old, companionLeaf);
            renamed = true;
            Verify(companionLeaf, expected, ShareRead | ShareDelete);
            directory.VerifyIdentity();
            return true;
        }
        catch (IOException)
        {
            if (renamed)
            {
                try { directory.Rename(old, recoveryLeaf); }
                catch (IOException) { /* Keep the guarded bytes at their current name. */ }
            }
            return false;
        }
    }

    private void Verify(string leaf, Stamp expected, uint sharing)
    {
        using var reopened = directory.Open(leaf, Read, sharing);
        if (reopened is null || ReadStamp(reopened) != expected)
            throw new IOException("The named companion no longer identifies the verified file.");
    }

    private static Stamp ReadStamp(SafeFileHandle file, int limit = CityAuthoringCodec.MaximumFileBytes) =>
        StampBytes(file, ReadBytes(file, limit));

    private static Stamp StampBytes(SafeFileHandle file, byte[] bytes) =>
        new(Identify(file), Convert.ToHexString(SHA256.HashData(bytes)));

    private static byte[] ReadBytes(SafeFileHandle file, int limit)
    {
        var length = RandomAccess.GetLength(file);
        if (length > limit) throw new IOException("The City file exceeds its size limit.");
        var bytes = new byte[(int)length];
        int offset = 0;
        while (offset < bytes.Length)
        {
            var read = RandomAccess.Read(file, bytes.AsSpan(offset), offset);
            if (read == 0) throw new EndOfStreamException();
            offset += read;
        }
        return bytes;
    }

    public void PublishImage(string path, byte[] png, Func<bool> isCurrent) => PublishImage(path, png, isCurrent, null);

    internal void PublishImage(string path, byte[] png, Func<bool> isCurrent, Action<SafeFileHandle>? remove)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (blocked || recoveryRequired) throw new IOException("Resolve the City companion before exporting.");
            using var baseFile = directory.Open(baseLeaf, Read, ShareRead);
            if (baseFile is null || ReadStamp(baseFile, CityContract.MaximumFileBytes) != baseStamp)
                throw new IOException("The City base changed.");
            using var companion = directory.Open(companionLeaf, Read, ShareRead);
            if (companion is null ? baseline is not null : ReadStamp(companion) != baseline)
                throw new IOException("The City companion changed.");
            directory.VerifyIdentity();
            CityImagePublisher.Publish(path, png, isCurrent, directory, baseLeaf, companionLeaf, remove);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            directory.Dispose();
        }
    }
}
