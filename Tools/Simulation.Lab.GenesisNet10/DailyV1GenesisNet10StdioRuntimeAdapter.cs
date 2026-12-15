using System;

internal sealed class DailyV1GenesisNet10StdioRuntimeAdapter : IDailyV1StdioRuntimeAdapter
{
    private readonly DailyV1StdioObservationProfile observationProfile;

    internal DailyV1GenesisNet10StdioRuntimeAdapter(
        DailyV1StdioObservationProfile observationProfile)
    {
        if (!Enum.IsDefined(typeof(DailyV1StdioObservationProfile), observationProfile))
            throw new ArgumentOutOfRangeException(nameof(observationProfile));
        this.observationProfile = observationProfile;
    }

    private sealed class StartPreparation
    {
        internal DailyV1NoSaveGenesisRuntimeIdentity Identity { get; set; }
        internal string BuildDigest { get; set; }
    }

    public bool TryPrepare(out object preparation, out string diagnosticCode)
    {
        preparation = null;
        diagnosticCode = "stdio-host-identity-capture-failed";
        // The identity contract anchors this assembly with the established Daily
        // encoder type name; the assembly MVID also binds the co-located Connected
        // World encoder implementation.
        Type observationEncoder = typeof(DailyV1ObservationV1Encoder);
        if (!DailyV1NoSaveGenesisRuntimeIdentity.TryCapture(
                typeof(Program),
                typeof(DailyV1StdioChildHost),
                observationEncoder,
                out DailyV1NoSaveGenesisRuntimeIdentity identity)
            || identity == null)
            return false;

        if (!DailyV1ObservationBuildIdentity.TryCompute(
                identity, out string buildDigest))
        {
            diagnosticCode = "stdio-build-identity-rejected";
            return false;
        }

        preparation = new StartPreparation
        {
            Identity = identity,
            BuildDigest = buildDigest
        };
        diagnosticCode = null;
        return true;
    }

    public bool TryStart(
        DailyV1PrivateScratchRoot privateScratchRoot,
        object preparation,
        out DailyV1StdioRuntimeBinding binding,
        out string diagnosticCode)
    {
        binding = null;
        diagnosticCode = "stdio-host-identity-rejected";
        if (!(preparation is StartPreparation start)
            || start.Identity == null || string.IsNullOrWhiteSpace(start.BuildDigest))
            return false;

        if (!DailyV1NoSaveGenesisRun.TryStart(
                privateScratchRoot,
                start.Identity,
                observationProfile == DailyV1StdioObservationProfile.ConnectedWorldV1
                    ? ConnectedWorldNoSaveGenesisProfile.Exact
                    : null,
                out DailyV1NoSaveGenesisRun run,
                out DailyV1NoSaveGenesisStartFailure failure)
            || run == null)
        {
            diagnosticCode = "stdio-core-start-rejected-"
                + failure.ToString().ToLowerInvariant();
            return false;
        }

        binding = new DailyV1StdioRuntimeBinding(
            start.BuildDigest, run.AdvanceAndObserve, run.Dispose, observationProfile);
        diagnosticCode = null;
        return true;
    }
}
