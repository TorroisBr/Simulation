using System;
using System.IO;
using System.Security;
using System.Runtime.CompilerServices;
using System.Threading;

[assembly: InternalsVisibleTo("Simulation.Lab.GenesisNet10")]
[assembly: InternalsVisibleTo("Simulation.Lab")]
[assembly: InternalsVisibleTo("Simulation.Core.Tests")]

internal interface IDailyV1NoSaveGenesisScratchRootLease
{
    bool TryGetOwnedEmptyRoot(out string rootPath);
}

internal enum DailyV1NoSaveGenesisStartFailure : byte
{
    None = 0,
    InvalidRuntimeIdentity = 1,
    InvalidFreshRoot = 2,
    StartupRejected = 3,
    PublishedSessionInvalid = 4
}

/// <summary>
/// Fixed .NET 10 NoSave Genesis run. It delegates advance, same-cut capture
/// and disposal to the existing Core observation run and never performs P12
/// slot admission, descriptor creation, save, load, or restore.
/// </summary>
internal sealed class DailyV1NoSaveGenesisRun : IDisposable
{
    private DailyV1LabObservationRun innerRun;

    private DailyV1NoSaveGenesisRun(
        DailyV1NoSaveGenesisRuntimeIdentity runtimeIdentity,
        DailyV1LabObservationRun innerRun,
        DailyV1ActiveRuntimeSession session)
    {
        RuntimeIdentity = runtimeIdentity;
        this.innerRun = innerRun;
        Session = session ?? throw new ArgumentNullException(nameof(session));
    }

    internal DailyV1NoSaveGenesisRuntimeIdentity RuntimeIdentity { get; }
    internal DailyV1ActiveRuntimeSession Session { get; }

    internal static bool TryStart(
        IDailyV1NoSaveGenesisScratchRootLease rootLease,
        DailyV1NoSaveGenesisRuntimeIdentity runtimeIdentity,
        out DailyV1NoSaveGenesisRun run,
        out DailyV1NoSaveGenesisStartFailure failure) =>
        TryStart(rootLease, runtimeIdentity, null, out run, out failure);

    internal static bool TryStart(
        IDailyV1NoSaveGenesisScratchRootLease rootLease,
        DailyV1NoSaveGenesisRuntimeIdentity runtimeIdentity,
        ConnectedWorldNoSaveGenesisProfile connectedWorldProfile,
        out DailyV1NoSaveGenesisRun run,
        out DailyV1NoSaveGenesisStartFailure failure)
    {
        run = null;
        failure = DailyV1NoSaveGenesisStartFailure.InvalidRuntimeIdentity;
        if (runtimeIdentity == null || !runtimeIdentity.MatchesCurrentProcess())
            return false;

        failure = DailyV1NoSaveGenesisStartFailure.InvalidFreshRoot;
        if (rootLease == null
            || !rootLease.TryGetOwnedEmptyRoot(out string trustedRoot)
            || !DailyV1LabObservationRun.TryValidateFreshRoot(trustedRoot, out string fullRoot)
            || !string.Equals(trustedRoot, fullRoot, StringComparison.OrdinalIgnoreCase))
            return false;

        failure = DailyV1NoSaveGenesisStartFailure.StartupRejected;
        DailyV1EffectiveDefinitions definitions;
        try
        {
            definitions = DailyV1LabSelectedReferenceInputs.CreateDefinitions();
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is InvalidOperationException || exception is OverflowException)
        {
            return false;
        }

        if (!rootLease.TryGetOwnedEmptyRoot(out string currentRoot)
            || !string.Equals(currentRoot, fullRoot, StringComparison.OrdinalIgnoreCase)
            || !DailyV1LabObservationRun.TryValidateFreshRoot(currentRoot, out string revalidatedRoot)
            || !string.Equals(revalidatedRoot, fullRoot, StringComparison.OrdinalIgnoreCase))
        {
            failure = DailyV1NoSaveGenesisStartFailure.InvalidFreshRoot;
            return false;
        }

        var application = new DailyV1Application();
        if (!application.TryStartNoSaveGenesis(
                definitions, runtimeIdentity, fullRoot, connectedWorldProfile,
                out DailyV1ActiveRuntimeSession publishedSession,
                out _)
            || publishedSession == null)
            return false;

        failure = DailyV1NoSaveGenesisStartFailure.PublishedSessionInvalid;
        if (!ReferenceEquals(application.CurrentRuntimeSession, publishedSession)
            || !ReferenceEquals(application.BoundNoSaveGenesisRuntimeIdentity, runtimeIdentity)
            || application.BoundHost != null
            || !ReferenceEquals(publishedSession.Definitions, definitions)
            || publishedSession.AdmissionContext?.Profile
                != SimulationRuntimeAdmissionProfile.UnityBootstrapDailyV1
            || publishedSession.P12CRoots == null
            || !publishedSession.P12CRoots.IsFor(publishedSession)
            || (connectedWorldProfile != null
                && (!connectedWorldProfile.IsExact
                    || publishedSession.GenesisComposition?.ConnectedWorldTopology == null))
            || (connectedWorldProfile == null
                && publishedSession.GenesisComposition?.ConnectedWorldTopology != null)
            || !WorldId.TryParse(publishedSession.WorldId?.Value, out _))
            return false;

        var sharedRun = new DailyV1LabObservationRun(
            application, publishedSession, definitions);
        run = new DailyV1NoSaveGenesisRun(runtimeIdentity, sharedRun, publishedSession);
        failure = DailyV1NoSaveGenesisStartFailure.None;
        return true;
    }

    internal DailyV1LabObservationAdvanceResult AdvanceAndObserve()
    {
        DailyV1LabObservationRun current = Volatile.Read(ref innerRun);
        return current == null
            ? new DailyV1LabObservationAdvanceResult(
                DailyV1LabObservationDisposition.RejectedBeforeAdvance,
                DailyV1LabObservationDiagnosticCode.Disposed,
                null,
                null)
            : current.AdvanceAndObserve();
    }

    public void Dispose()
    {
        Interlocked.Exchange(ref innerRun, null)?.Dispose();
    }
}
