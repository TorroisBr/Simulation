using System;
using System.Threading;

internal interface IDailyV1StdioRuntimeAdapter
{
    bool TryPrepare(out object preparation, out string diagnosticCode);

    bool TryStart(
        DailyV1PrivateScratchRoot privateScratchRoot,
        object preparation,
        out DailyV1StdioRuntimeBinding binding,
        out string diagnosticCode);
}

internal enum DailyV1StdioObservationProfile : byte
{
    DailyV1 = 0,
    ConnectedWorldV1 = 1
}

/// <summary>Closed startup selector; invalid vectors fail before host preparation or world creation.</summary>
internal static class DailyV1StdioObservationProfileSelector
{
    internal const string HostVerb = "serve-daily-stdio-v1";
    internal const string ConnectedWorldArgument = "--runtime-profile";
    internal const string ConnectedWorldProfile = "ConnectedWorld-Daily-NoSave-v1";

    internal static bool TrySelect(
        string[] args,
        out DailyV1StdioObservationProfile profile)
    {
        profile = DailyV1StdioObservationProfile.DailyV1;
        if (args == null) return false;
        if (args.Length == 1
            && string.Equals(args[0], HostVerb, StringComparison.Ordinal))
            return true;
        if (args.Length == 3
            && string.Equals(args[0], HostVerb, StringComparison.Ordinal)
            && string.Equals(args[1], ConnectedWorldArgument, StringComparison.Ordinal)
            && string.Equals(args[2], ConnectedWorldProfile, StringComparison.Ordinal))
        {
            profile = DailyV1StdioObservationProfile.ConnectedWorldV1;
            return true;
        }

        return false;
    }
}

/// <summary>Host-specific Core run bound to the shared stdio state machine.</summary>
internal sealed class DailyV1StdioRuntimeBinding : IDisposable
{
    private readonly Func<DailyV1LabObservationAdvanceResult> advance;
    private Action dispose;
    private int disposed;

    internal DailyV1StdioRuntimeBinding(
        string buildDigest,
        Func<DailyV1LabObservationAdvanceResult> advance,
        Action dispose) : this(
            buildDigest, advance, dispose, DailyV1StdioObservationProfile.DailyV1)
    {
    }

    internal DailyV1StdioRuntimeBinding(
        string buildDigest,
        Func<DailyV1LabObservationAdvanceResult> advance,
        Action dispose,
        DailyV1StdioObservationProfile observationProfile)
    {
        if (string.IsNullOrWhiteSpace(buildDigest))
            throw new ArgumentException("A host build identity digest is required.", nameof(buildDigest));
        if (!Enum.IsDefined(typeof(DailyV1StdioObservationProfile), observationProfile))
            throw new ArgumentOutOfRangeException(nameof(observationProfile));
        BuildDigest = buildDigest;
        this.advance = advance ?? throw new ArgumentNullException(nameof(advance));
        this.dispose = dispose ?? throw new ArgumentNullException(nameof(dispose));
        ObservationProfile = observationProfile;
    }

    internal string BuildDigest { get; }
    internal DailyV1StdioObservationProfile ObservationProfile { get; }

    internal DailyV1LabObservationAdvanceResult AdvanceAndObserve()
    {
        if (Volatile.Read(ref disposed) != 0)
            return null;
        return advance();
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref disposed, 1) != 0) return;
        Interlocked.Exchange(ref dispose, null)?.Invoke();
    }
}
