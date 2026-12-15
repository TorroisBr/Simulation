using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Fixed opt-in Connected World profile. It uses the existing NoSave Daily
/// runtime substrate but keeps its populated site/topology census separate
/// from Daily-v1's exact-empty P12 owner sections.
/// </summary>
internal sealed class ConnectedWorldNoSaveGenesisProfile
{
    internal const string ProfileId = "ConnectedWorld-Daily-NoSave-v1";
    internal const string ObservationProfileId = "atlas.connected-world/v1";
    internal const string CityDefinitionId = "CAMPO_VERDE";
    // These values are the selected P10-SampleRuin.asset identity and data,
    // projected as immutable Core values for the fixed .NET NoSave profile.
    internal const string RuinDefinitionId = "site/p10-sample-ruin";
    internal const string RuinLabel = "Sample Ruin";
    internal const string RuinKind = "Ruin";
    internal const string CityP8LocationId = "location/cw2/campo-verde";
    internal const string RuinLocationId = "location/sample-origin";
    internal const string EntryFixtureKey = "entrance";
    internal const string InteriorFixtureKey = "inner-chamber";

    internal static string CreateP10PlaceSemanticId(string fixtureKey) =>
        LocalTopologyStableKeyEncoding.Encode(
            "p10.local-topology/place/v1", RuinDefinitionId, fixtureKey);

    internal static string CreateP10ConnectionSemanticId(string fixtureKey) =>
        LocalTopologyStableKeyEncoding.Encode(
            "p10.local-topology/connection/v1", RuinDefinitionId, fixtureKey);

    internal DailyV1ExplorableSiteDefinition AuthoredRuinDefinition { get; }

    internal static ConnectedWorldNoSaveGenesisProfile Exact { get; } =
        new ConnectedWorldNoSaveGenesisProfile(CreateSelectedAuthoredRuinDefinition());

    private ConnectedWorldNoSaveGenesisProfile(
        DailyV1ExplorableSiteDefinition authoredRuinDefinition)
    {
        AuthoredRuinDefinition = authoredRuinDefinition
            ?? throw new ArgumentNullException(nameof(authoredRuinDefinition));
    }

    private static DailyV1ExplorableSiteDefinition CreateSelectedAuthoredRuinDefinition() =>
        new DailyV1ExplorableSiteDefinition(
            "ExplorableSiteData",
            RuinDefinitionId,
            new DailyV1ExplorableSiteData(
                RuinDefinitionId,
                RuinLabel,
                new DailyV1EnumValue((int)ConnectedWorldSiteKind.Ruin, RuinKind)));

    internal bool IsExact =>
        string.Equals(ProfileId, "ConnectedWorld-Daily-NoSave-v1", StringComparison.Ordinal)
        && string.Equals(ObservationProfileId, "atlas.connected-world/v1", StringComparison.Ordinal)
        && AuthoredRuinDefinition != null
        && string.Equals(AuthoredRuinDefinition.DefinitionId, RuinDefinitionId, StringComparison.Ordinal)
        && AuthoredRuinDefinition.Values != null
        && string.Equals(AuthoredRuinDefinition.Values.siteName, RuinLabel, StringComparison.Ordinal)
        && AuthoredRuinDefinition.Kind != null
        && AuthoredRuinDefinition.Kind.Value == (int)ConnectedWorldSiteKind.Ruin
        && string.Equals(AuthoredRuinDefinition.Kind.Spelling, RuinKind, StringComparison.Ordinal);
}

internal enum ConnectedWorldSiteKind
{
    Ruin = 1
}

internal interface IConnectedWorldGenesisIdentityRegistry : ILocalTopologyIdentityRegistry
{
    bool TryRegisterExplorableSite(ExplorableSiteRuntime site, out string diagnostic);
    void RollbackGenesisExplorableSite(ExplorableSiteRuntime site);
    bool IsConnectedWorldWritesSealed { get; }
    bool TrySealConnectedWorldWrites(ConnectedWorldTopologyRuntime owner, LocalTopologyStore.ConnectedWorldSealToken sealToken, out string diagnostic);
    void RollbackConnectedWorldSealForGenesisFailure(ConnectedWorldTopologyRuntime owner, LocalTopologyStore.ConnectedWorldSealToken sealToken);
}

/// <summary>Unpublished, sealed topology sidecar for one exact NoSave Core session.</summary>
internal sealed class ConnectedWorldTopologyRuntime
{
    private readonly ConnectedWorldTopologyGenesisBindings bindings;
    private readonly IConnectedWorldGenesisIdentityRegistry identityRegistry;
    private readonly ExplorableSiteStore sites;
    private readonly LocalTopologyStore topologies;
    private readonly SpatialAuthorityStore spatialAuthority;
    private readonly LegacySpatialAnchorBindingStore anchorBindings;
    private readonly ExplorableSiteRuntime site;
    private readonly bool cityBindingAdded;
    private readonly bool siteBindingAdded;
    private readonly bool cityAnchorAdded;
    private readonly bool siteAnchorAdded;
    private readonly bool cityLocationAdded;
    private readonly LocationRecord cityLocationRecord;
    private readonly long cityLocationRevisionAfterRegistration;
    private readonly DailyV1GenesisComposition genesisComposition;
    private volatile bool isPublished;
    private readonly object publicationSyncRoot = new object();
    private bool genesisRolledBack;
    private object pendingApplicationSessionExchangeMark;

    internal ConnectedWorldTopologyGenesisBindings Bindings => bindings;
    internal ExplorableSiteRuntime Site => site;
    internal ExplorableSiteStore Sites => sites;
    internal LocalTopologyStore Topologies => topologies;
    internal SpatialAuthorityStore SpatialAuthority => spatialAuthority;
    internal LegacySpatialAnchorBindingStore AnchorBindings => anchorBindings;
    internal IConnectedWorldGenesisIdentityRegistry IdentityRegistry => identityRegistry;
    internal DailyV1GenesisComposition GenesisComposition => genesisComposition;
    internal bool IsPublished => isPublished;
    internal bool TryMarkPublishedByApplicationSessionExchange(out object attemptToken)
    {
        attemptToken = null;
        lock (publicationSyncRoot)
        {
            if (isPublished || genesisRolledBack
                || pendingApplicationSessionExchangeMark != null
                || !topologies.IsConnectedWorldSealed
                || !sites.IsConnectedWorldWritesSealed
                || !spatialAuthority.IsConnectedWorldWritesSealed
                || !anchorBindings.IsConnectedWorldWritesSealed
                || !identityRegistry.IsConnectedWorldWritesSealed
                || !TryValidateOwnerBindings(bindings, out _))
                return false;
            attemptToken = new object();
            isPublished = true;
            pendingApplicationSessionExchangeMark = attemptToken;
            return true;
        }
    }

    internal void CommitApplicationSessionExchangeMark(object attemptToken)
    {
        lock (publicationSyncRoot)
        {
            if (attemptToken == null || !isPublished
                || !ReferenceEquals(pendingApplicationSessionExchangeMark, attemptToken)
                || genesisRolledBack)
                throw new InvalidOperationException("Connected World publication mark is not awaiting commit.");
            pendingApplicationSessionExchangeMark = null;
        }
    }

    internal void RollbackApplicationSessionExchangeMark(object attemptToken)
    {
        lock (publicationSyncRoot)
        {
            if (attemptToken == null || !isPublished
                || !ReferenceEquals(pendingApplicationSessionExchangeMark, attemptToken)
                || genesisRolledBack)
                throw new InvalidOperationException("Connected World publication mark cannot be rolled back outside a failed session exchange.");
            isPublished = false;
            pendingApplicationSessionExchangeMark = null;
        }
    }
    internal bool HasExactAnchorCensusWitness => anchorBindings != null
        && anchorBindings.IsExactConnectedWorldCensusWitness(anchorBindings.Count, anchorBindings.Revision);

    internal ConnectedWorldTopologyRuntime(
        ConnectedWorldTopologyGenesisBindings bindings,
        DailyV1GenesisComposition genesisComposition,
        IConnectedWorldGenesisIdentityRegistry identityRegistry,
        ExplorableSiteStore sites,
        LocalTopologyStore topologies,
        SpatialAuthorityStore spatialAuthority,
        LegacySpatialAnchorBindingStore anchorBindings,
        ExplorableSiteRuntime site,
        bool cityBindingAdded,
        bool siteBindingAdded,
        bool cityAnchorAdded,
        bool siteAnchorAdded,
        bool cityLocationAdded,
        LocationRecord cityLocationRecord,
        long cityLocationRevisionAfterRegistration)
    {
        this.bindings = bindings ?? throw new ArgumentNullException(nameof(bindings));
        this.genesisComposition = genesisComposition;
        this.identityRegistry = identityRegistry ?? throw new ArgumentNullException(nameof(identityRegistry));
        this.sites = sites ?? throw new ArgumentNullException(nameof(sites));
        this.topologies = topologies ?? throw new ArgumentNullException(nameof(topologies));
        this.spatialAuthority = spatialAuthority ?? throw new ArgumentNullException(nameof(spatialAuthority));
        this.anchorBindings = anchorBindings ?? throw new ArgumentNullException(nameof(anchorBindings));
        this.site = site ?? throw new ArgumentNullException(nameof(site));
        this.cityBindingAdded = cityBindingAdded;
        this.siteBindingAdded = siteBindingAdded;
        this.cityAnchorAdded = cityAnchorAdded;
        this.siteAnchorAdded = siteAnchorAdded;
        this.cityLocationAdded = cityLocationAdded;
        this.cityLocationRecord = cityLocationRecord;
        this.cityLocationRevisionAfterRegistration = cityLocationRevisionAfterRegistration;
    }

    internal bool TryRollbackUnpublishedGenesis(
        DailyV1GenesisComposition composition,
        out string diagnostic)
    {
        lock (publicationSyncRoot)
            return TryRollbackUnpublishedGenesisCore(composition, out diagnostic);
    }

    private bool TryRollbackUnpublishedGenesisCore(
        DailyV1GenesisComposition composition,
        out string diagnostic)
    {
        diagnostic = null;
        if (composition == null
            || !ReferenceEquals(composition, genesisComposition)
            || isPublished
            || genesisRolledBack
            || (composition.ConnectedWorldTopology != null
                && !ReferenceEquals(composition.ConnectedWorldTopology, this)))
            return Fail("Connected World rollback requires its exact unpublished genesis composition.", out diagnostic);

        try
        {
            if (topologies.IsConnectedWorldSealed)
                topologies.RollbackConnectedWorldSealForGenesisFailure(this);
            if (topologies.TryGetTopologyForOwner(bindings.SiteRuntimeId, out LocalTopologyRuntime siteTopology))
                topologies.RollbackGenesisTopology(siteTopology);
            if (topologies.TryGetTopologyForOwner(bindings.CityRuntimeId, out LocalTopologyRuntime cityTopology))
                topologies.RollbackGenesisTopology(cityTopology);
            if (siteAnchorAdded)
                anchorBindings.RollbackGenesisBinding(
                    SpatialAnchorOwnerKind.ExplorableSite, bindings.SiteRuntimeId, bindings.SiteLocationId);
            if (cityAnchorAdded)
                anchorBindings.RollbackGenesisBinding(
                    SpatialAnchorOwnerKind.City, bindings.CityRuntimeId, bindings.CityLocationId);
            if (identityRegistry.TryGetTopologyOwnerIdentity(
                    LocalTopologyOwnerKind.ExplorableSite, bindings.SiteRuntimeId, out _))
                identityRegistry.RollbackGenesisExplorableSite(site);
            if (ReferenceEquals(sites.GetByRuntimeId(bindings.SiteRuntimeId), site))
                sites.RollbackGenesisSite(site);
            if (siteBindingAdded)
                spatialAuthority.RollbackGenesisTopologyBinding(
                    LocalTopologyOwnerKind.ExplorableSite, bindings.SiteRuntimeId, bindings.SiteLocationId);
            if (cityBindingAdded)
                spatialAuthority.RollbackGenesisTopologyBinding(
                    LocalTopologyOwnerKind.City, bindings.CityRuntimeId, bindings.CityLocationId);
            if (cityLocationAdded)
                spatialAuthority.RollbackGenesisLocation(
                    cityLocationRecord, cityLocationRevisionAfterRegistration);
            if (ReferenceEquals(composition.ConnectedWorldTopology, this)
                && !composition.TryDetachConnectedWorldTopologyForGenesisRollback(this))
                return Fail("Connected World rollback could not detach the exact private profile owner.", out diagnostic);
            genesisRolledBack = true;
            return true;
        }
        catch (Exception exception)
        {
            return Fail("Connected World outer genesis rollback failed: " + exception.Message, out diagnostic);
        }
    }

    internal bool TryAdmitAdvance(
        DailyV1ActiveRuntimeSession session,
        DailyV1ApplicationSessionGate<DailyV1ActiveRuntimeSession>.RuntimeAdvanceOperation operation,
        out string diagnostic)
    {
        diagnostic = null;
        if (session == null || operation == null
            || !ReferenceEquals(session.GenesisComposition?.ConnectedWorldTopology, this)
            || !ReferenceEquals(operation.ExpectedSession, session)
            || !operation.IsOwnedByCurrentThread()
            || session.ExecutionBoundaryState.ActiveOperationCount != 0
            || session.ExecutionBoundaryState.AdvanceLeaseHeld
            || !topologies.IsConnectedWorldSealed
            || !TryValidateOwnerBindings(bindings, out diagnostic))
            return Fail(diagnostic ?? "Connected World advance admission rejected an unsealed or mismatched populated owner graph.", out diagnostic);
        return true;
    }

    internal bool TryValidateOwnerBindings(
        ConnectedWorldTopologyGenesisBindings candidate,
        out string diagnostic)
    {
        diagnostic = null;
        if (!topologies.IsConnectedWorldSealed)
            return Fail("Connected World owner validation requires the sealed production topology.", out diagnostic);
        return candidate != null
            && candidate.TryValidate(identityRegistry, topologies, sites, spatialAuthority,
                anchorBindings, out diagnostic);
    }

    internal bool TryCaptureSnapshot<TObservation>(
        DailyV1ActiveRuntimeSession session,
        string expectedWorldId,
        long expectedAbsoluteDay,
        long expectedCompletedSequence,
        long expectedSpatialRevision,
        long expectedIdentityIndexRevision,
        long expectedAnchorRevision,
        Func<ConnectedWorldOwnerSnapshot, TObservation> copyObservation,
        out TObservation observation,
        out string diagnostic)
        where TObservation : class
    {
        observation = null;
        diagnostic = null;
        if (session == null
            || string.IsNullOrWhiteSpace(expectedWorldId)
            || !ReferenceEquals(session.GenesisComposition?.ConnectedWorldTopology, this)
            || !ReferenceEquals(session.WorldId, session.ExecutionBoundaryState.WorldId)
            || !string.Equals(session.WorldId?.Value, expectedWorldId, StringComparison.Ordinal)
            || session.SimulationTime?.AbsoluteDay != expectedAbsoluteDay
            || session.ExecutionBoundaryState.CompletedCoreSequence != expectedCompletedSequence
            || expectedSpatialRevision < 0L || expectedIdentityIndexRevision < 0L
            || expectedAnchorRevision < 0L || copyObservation == null
            || session.ExecutionBoundaryState.ActiveOperationCount != 0
            || session.ExecutionBoundaryState.AdvanceLeaseHeld)
            return Fail("Connected World capture requires the exact live completed session and expected boundary.", out diagnostic);

        LegacySpatialAnchorBindingStore anchors = session.GenesisComposition.LegacySpatialAnchorBindings;
        if (!ReferenceEquals(anchors, anchorBindings) || anchors.Revision != expectedAnchorRevision)
            return Fail("The Daily anchor revision changed before the Connected World copy.", out diagnostic);

        DailyCaptureEligibilityToken token = session.ExecutionBoundaryState.CurrentCaptureToken;
        if (token == null
            || token.BoundaryProvenance != DailyCaptureBoundaryProvenance.CompletedAdvance
            || !ReferenceEquals(token.WorldId, session.WorldId)
            || token.AbsoluteDay != expectedAbsoluteDay
            || token.CompletedCoreSequence != expectedCompletedSequence)
            return Fail("Connected World capture has no matching completed Daily boundary token.", out diagnostic);

        var cut = new ConnectedWorldCompletedCut(session, token);
        if (!topologies.TryCaptureConnectedWorldOwnerCut(
                bindings, sites, spatialAuthority, anchorBindings, cut,
                out LocalTopologyOwnerCutWitness beforeCopy, out diagnostic)
            || beforeCopy == null)
            return Fail(diagnostic ?? "The sealed Connected World topology could not be captured before copying.", out diagnostic);
        if (beforeCopy.SpatialAuthorityRevision != expectedSpatialRevision
            || beforeCopy.CoreIdentityIndexRevision != expectedIdentityIndexRevision)
            return Fail("Daily and Connected World observations do not share the exact spatial and identity revisions.", out diagnostic);

        if (!topologies.TryGetTopologyForOwner(bindings.SiteRuntimeId, out _)
            || !ReferenceEquals(sites.GetByRuntimeId(bindings.SiteRuntimeId), site)
            || !string.Equals(site.SiteInstanceId, bindings.SiteInstanceId, StringComparison.Ordinal)
            || !string.Equals(site.DefinitionId, bindings.SiteDefinitionId, StringComparison.Ordinal)
            || site.Definition == null || site.Definition.Values == null
            || site.Definition.Kind == null
            || site.Definition.Kind.Value != (int)ConnectedWorldSiteKind.Ruin
            || !string.Equals(site.Location?.RuntimeId, bindings.SiteLocationId.Value, StringComparison.Ordinal))
            return Fail("The captured authored Ruin no longer matches its exact installed owner.", out diagnostic);

        var ownerSnapshot = new ConnectedWorldOwnerSnapshot(bindings, beforeCopy.TopologyStamp);
        TObservation copiedObservation = copyObservation(ownerSnapshot);
        if (copiedObservation == null)
            return Fail("The Connected World observation copy returned no detached value.", out diagnostic);

        if (!topologies.TryCaptureConnectedWorldOwnerCut(
                bindings, sites, spatialAuthority, anchorBindings, cut,
                out LocalTopologyOwnerCutWitness afterCopy, out diagnostic)
            || afterCopy == null
            || !SameWitness(beforeCopy, afterCopy)
            || afterCopy.SpatialAuthorityRevision != expectedSpatialRevision
            || afterCopy.CoreIdentityIndexRevision != expectedIdentityIndexRevision
            || anchors.Revision != expectedAnchorRevision
            || !ReferenceEquals(session.GenesisComposition?.ConnectedWorldTopology, this)
            || !ReferenceEquals(session.ExecutionBoundaryState.CurrentCaptureToken, token)
            || session.ExecutionBoundaryState.ActiveOperationCount != 0
            || session.ExecutionBoundaryState.AdvanceLeaseHeld
            || session.SimulationTime?.AbsoluteDay != expectedAbsoluteDay
            || session.ExecutionBoundaryState.CompletedCoreSequence != expectedCompletedSequence)
            return Fail(diagnostic ?? "The Connected World owner cut changed while the approved row was copied.", out diagnostic);

        observation = copiedObservation;
        return true;
    }

    private static bool SameWitness(LocalTopologyOwnerCutWitness left, LocalTopologyOwnerCutWitness right) =>
        left != null && right != null
        && ReferenceEquals(left.CensusOwnerIdentity, right.CensusOwnerIdentity)
        && ReferenceEquals(left.BoundaryOwnerIdentity, right.BoundaryOwnerIdentity)
        && left.CompletedBoundary == right.CompletedBoundary
        && left.TopologyRevision == right.TopologyRevision
        && left.CensusRevision == right.CensusRevision
        && left.CoreIdentityIndexRevision == right.CoreIdentityIndexRevision
        && left.AnchorRevision == right.AnchorRevision
        && left.SiteStoreRevision == right.SiteStoreRevision
        && left.SpatialAuthorityRevision == right.SpatialAuthorityRevision
        && left.TopologyMutationEpoch == right.TopologyMutationEpoch
        && string.Equals(left.CityRuntimeId, right.CityRuntimeId, StringComparison.Ordinal)
        && string.Equals(left.CityLocationId, right.CityLocationId, StringComparison.Ordinal)
        && string.Equals(left.SiteRuntimeId, right.SiteRuntimeId, StringComparison.Ordinal)
        && string.Equals(left.SiteInstanceId, right.SiteInstanceId, StringComparison.Ordinal)
        && string.Equals(left.DefinitionId, right.DefinitionId, StringComparison.Ordinal)
        && string.Equals(left.SiteLocationId, right.SiteLocationId, StringComparison.Ordinal)
        && string.Equals(left.TopologyStamp, right.TopologyStamp, StringComparison.Ordinal);

    private static bool Fail(string message, out string diagnostic)
    {
        diagnostic = message;
        return false;
    }

    private sealed class ConnectedWorldCompletedCut : ILocalTopologyCompletedCutIdentity
    {
        private readonly DailyV1ActiveRuntimeSession session;
        private readonly DailyCaptureEligibilityToken token;

        internal ConnectedWorldCompletedCut(
            DailyV1ActiveRuntimeSession session,
            DailyCaptureEligibilityToken token)
        {
            this.session = session;
            this.token = token;
        }

        public bool IsCompleted =>
            session != null && token != null
            && ReferenceEquals(session.ExecutionBoundaryState.CurrentCaptureToken, token)
            && token.BoundaryProvenance == DailyCaptureBoundaryProvenance.CompletedAdvance
            && token.CompletedCoreSequence == session.ExecutionBoundaryState.CompletedCoreSequence
            && token.AbsoluteDay == session.SimulationTime.AbsoluteDay;

        public long CompletedBoundary => token?.CompletedCoreSequence ?? 0L;
        public object OwnerIdentity => session;
    }
}

internal static class ConnectedWorldTopologyGenesisComposer
{
    internal static bool TryCompose(
        ConnectedWorldNoSaveGenesisProfile profile,
        DailyV1GenesisComposition daily,
        out ConnectedWorldTopologyRuntime connectedWorld,
        out string diagnostic)
    {
        connectedWorld = null;
        diagnostic = null;
        if (profile == null || !profile.IsExact
            || daily == null || daily.AdmissionContext?.Profile
                != SimulationRuntimeAdmissionProfile.UnityBootstrapDailyV1
            || daily.ExplorableSites == null || daily.ExplorableSites.Count != 0
            || daily.ExplorableSites.Revision != 0L
            || !ReferenceEquals(daily.OwnerGraph.ExplorableSites, daily.ExplorableSites)
            || daily.OwnerGraph.Cities == null || daily.OwnerGraph.Cities.Count == 0
            || daily.SpatialAuthority == null || daily.OwnerGraph.RuntimeIdentityIndex == null)
            return Fail("Connected World requires the exact selected Daily NoSave genesis draft and separate empty Daily site root.", out diagnostic);

        DailyV1CityRuntimeOwners city = null;
        foreach (DailyV1CityRuntimeOwners candidate in daily.OwnerGraph.Cities)
            if (string.Equals(candidate?.Definition?.DefinitionId,
                    ConnectedWorldNoSaveGenesisProfile.CityDefinitionId, StringComparison.Ordinal))
            {
                if (city != null)
                    return Fail("Connected World City selection is ambiguous.", out diagnostic);
                city = candidate;
            }
        if (city == null || city.LocationRuntimeId == null
            || daily.OwnerGraph.Cities.Count != daily.Definitions.Cities.Count)
            return Fail("Connected World requires the exact existing selected City owner roster.", out diagnostic);

        DailyV1ExplorableSiteDefinition siteDefinition = profile.AuthoredRuinDefinition;
        if (siteDefinition == null || siteDefinition.Values == null
            || !string.Equals(siteDefinition.DefinitionId,
                ConnectedWorldNoSaveGenesisProfile.RuinDefinitionId, StringComparison.Ordinal)
            || !string.Equals(siteDefinition.Values.siteName,
                ConnectedWorldNoSaveGenesisProfile.RuinLabel, StringComparison.Ordinal)
            || siteDefinition.Kind == null
            || siteDefinition.Kind.Value != (int)ConnectedWorldSiteKind.Ruin
            || !string.Equals(siteDefinition.Kind.Spelling,
                ConnectedWorldNoSaveGenesisProfile.RuinKind, StringComparison.Ordinal))
            return Fail("Connected World requires its separately selected authored P10-A Ruin profile input.", out diagnostic);

        var ruinLocationId = new LocationId(daily.Definitions.Configuration?.authoredLocationId);
        var cityLocationId = new LocationId(ConnectedWorldNoSaveGenesisProfile.CityP8LocationId);
        if (string.IsNullOrWhiteSpace(ruinLocationId.Value)
            || cityLocationId == ruinLocationId
            || !string.Equals(ruinLocationId.Value,
                ConnectedWorldNoSaveGenesisProfile.RuinLocationId, StringComparison.Ordinal)
            || daily.SpatialAuthority.Locations.Count != 1
            || daily.SpatialAuthority.LocalTopologyBindings.Count != 0
            || daily.SpatialAuthority.TryGet(cityLocationId, out _)
            || !daily.SpatialAuthority.TryGet(ruinLocationId, out LocationRecord ruinLocation)
            || ruinLocation == null
            || !daily.SpatialAuthority.TryGet(ruinLocation.AnchorHexId, out HexRecord ruinHex)
            || ruinHex == null)
            return Fail("Connected World requires its exact authored Ruin Location and a distinct City Location in the fixed selected P8 draft.", out diagnostic);

        string definitionId = ConnectedWorldNoSaveGenesisProfile.RuinDefinitionId;
        string siteInstanceId = LocalTopologySemanticOwnerReference.CreateP10ALegacySiteInstanceId(definitionId);
        string siteRuntimeId = daily.RuntimeIdAllocator.AllocateExplorableSiteId();
        var site = new ExplorableSiteRuntime(
            siteRuntimeId, siteDefinition, new SpatialLocationRuntime(ruinLocationId.Value), siteInstanceId);
        var siteStore = new ExplorableSiteStore();
        var identities = new ConnectedWorldCoreLocalTopologyIdentityRegistry(
            daily.OwnerGraph.RuntimeIdentityIndex, daily.OwnerGraph.Cities, siteStore);
        var localTopologyStore = new LocalTopologyStore(identities);
        var bindings = new ConnectedWorldTopologyGenesisBindings(
            city.RuntimeId, cityLocationId,
            site.RuntimeId, site.SiteInstanceId, site.DefinitionId, ruinLocationId,
            ConnectedWorldNoSaveGenesisProfile.CreateP10PlaceSemanticId(
                ConnectedWorldNoSaveGenesisProfile.EntryFixtureKey),
            ConnectedWorldNoSaveGenesisProfile.CreateP10PlaceSemanticId(
                ConnectedWorldNoSaveGenesisProfile.InteriorFixtureKey),
            daily.OwnerGraph.Cities.Count);

        ConnectedWorldTopologyRuntime candidateOwner = null;
        bool cityBindingAdded = false;
        bool siteBindingAdded = false;
        bool cityAnchorAdded = false;
        bool siteAnchorAdded = false;
        bool siteStoreAdded = false;
        bool siteIdentityAdded = false;
        bool cityTopologyAdded = false;
        bool siteTopologyAdded = false;
        bool cityLocationAdded = false;
        LocationRecord cityLocationRecord = null;
        long cityLocationRevisionAfterRegistration = 0L;
        LocalTopologyRuntime cityTopology = null;
        LocalTopologyRuntime siteTopology = null;
        LegacySpatialAnchorBindingStore anchorBindings = daily.LegacySpatialAnchorBindings;
        if (anchorBindings == null
            || !ReferenceEquals(anchorBindings.SpatialLocationLookup, daily.SpatialAuthority))
            return Fail("Connected World requires the selected P8 City/Site anchor owner.", out diagnostic);

        try
        {
            cityLocationRecord = new LocationRecord(
                cityLocationId, new HexId(ruinLocation.AnchorHexId.Value));
            if (!daily.SpatialAuthority.TryRegisterLocation(
                    cityLocationRecord, out SpatialAuthorityFailure locationFailure))
                throw new InvalidOperationException(
                    "Connected World could not register its designated City P8 Location: " + locationFailure);
            cityLocationAdded = true;
            cityLocationRevisionAfterRegistration = daily.SpatialAuthority.Revision;

            if (!EnsureBinding(daily.SpatialAuthority,
                    LocalTopologyOwnerKind.City, city.RuntimeId, cityLocationId,
                    out cityBindingAdded, out diagnostic)
                || !EnsureBinding(daily.SpatialAuthority,
                    LocalTopologyOwnerKind.ExplorableSite, site.RuntimeId, ruinLocationId,
                    out siteBindingAdded, out diagnostic))
                throw new InvalidOperationException(diagnostic);

            bool cityAnchorExisted = anchorBindings.TryGet(
                new SpatialAnchorOwnerId(SpatialAnchorOwnerKind.City, city.RuntimeId), out _);
            if (!anchorBindings.TryBindCity(city.RuntimeId, cityLocationId,
                    out SpatialAnchorBindingFailure cityAnchorFailure))
                throw new InvalidOperationException(
                    "Connected World could not install the designated City P8 anchor: " + cityAnchorFailure);
            cityAnchorAdded = !cityAnchorExisted;

            if (!siteStore.Add(site))
                throw new InvalidOperationException("Connected World could not install its authored Ruin site in the private profile store.");
            siteStoreAdded = true;
            if (!identities.TryRegisterExplorableSite(site, out diagnostic))
                throw new InvalidOperationException(diagnostic);
            siteIdentityAdded = true;
            if (!anchorBindings.TryBindConnectedWorldSiteForGenesis(siteStore, site, ruinLocationId,
                    out SpatialAnchorBindingFailure siteAnchorFailure))
                throw new InvalidOperationException(
                    "Connected World could not install the authored Ruin P8 anchor: " + siteAnchorFailure);
            siteAnchorAdded = true;

            cityTopology = new LocalTopologyRuntime(
                LocalTopologyOwnerReference.ForCity(city), identities);
            if (!localTopologyStore.TryAddTopology(cityTopology, out diagnostic))
                throw new InvalidOperationException(diagnostic);
            cityTopologyAdded = true;

            var ruinOwner = LocalTopologyOwnerReference.ForSemanticExplorableSite(site, ruinLocationId);
            siteTopology = new LocalTopologyRuntime(ruinOwner, identities);
            LocalPlaceRuntime entry = NewPlace(
                daily.RuntimeIdAllocator,
                ConnectedWorldNoSaveGenesisProfile.CreateP10PlaceSemanticId("entrance"),
                "Entrance", identities);
            LocalPlaceRuntime courtyard = NewPlace(
                daily.RuntimeIdAllocator,
                ConnectedWorldNoSaveGenesisProfile.CreateP10PlaceSemanticId("courtyard"),
                "Courtyard", identities);
            LocalPlaceRuntime interior = NewPlace(
                daily.RuntimeIdAllocator,
                ConnectedWorldNoSaveGenesisProfile.CreateP10PlaceSemanticId("inner-chamber"),
                "Inner Chamber", identities);
            if (!siteTopology.AddPlace(entry, isEntryPoint: true)
                || !siteTopology.AddPlace(courtyard)
                || !siteTopology.AddPlace(interior)
                || !siteTopology.AddConnection(new LocalTopologyConnectionRuntime(
                    daily.RuntimeIdAllocator, entry, courtyard, 1f,
                    semanticId: ConnectedWorldNoSaveGenesisProfile.CreateP10ConnectionSemanticId("entrance-to-courtyard")))
                || !siteTopology.AddConnection(new LocalTopologyConnectionRuntime(
                    daily.RuntimeIdAllocator, courtyard, interior, 1f,
                    semanticId: ConnectedWorldNoSaveGenesisProfile.CreateP10ConnectionSemanticId("courtyard-to-inner-chamber"))))
                throw new InvalidOperationException("Connected World authored Ruin graph draft rejected a required place or directed connection.");

            if (!localTopologyStore.TryAddTopology(siteTopology, out diagnostic))
                throw new InvalidOperationException(diagnostic);
            siteTopologyAdded = true;

            candidateOwner = new ConnectedWorldTopologyRuntime(
                bindings, daily, identities, siteStore, localTopologyStore,
                daily.SpatialAuthority, anchorBindings, site,
                cityBindingAdded, siteBindingAdded,
                cityAnchorAdded, siteAnchorAdded,
                cityLocationAdded, cityLocationRecord,
                cityLocationRevisionAfterRegistration);
            if (!localTopologyStore.TrySealConnectedWorld(
                    bindings, siteStore, daily.SpatialAuthority, anchorBindings,
                    candidateOwner, out diagnostic))
                throw new InvalidOperationException(diagnostic);

            connectedWorld = candidateOwner;
            return true;
        }
        catch (Exception exception)
        {
            try
            {
                if (localTopologyStore.IsConnectedWorldSealed)
                    localTopologyStore.RollbackConnectedWorldSealForGenesisFailure(candidateOwner);
                if (siteTopologyAdded) localTopologyStore.RollbackGenesisTopology(siteTopology);
                if (cityTopologyAdded) localTopologyStore.RollbackGenesisTopology(cityTopology);
                if (siteAnchorAdded)
                    anchorBindings.RollbackGenesisBinding(
                        SpatialAnchorOwnerKind.ExplorableSite, site.RuntimeId, ruinLocationId);
                if (cityAnchorAdded)
                    anchorBindings.RollbackGenesisBinding(
                        SpatialAnchorOwnerKind.City, city.RuntimeId, cityLocationId);
                if (siteIdentityAdded) identities.RollbackGenesisExplorableSite(site);
                if (siteStoreAdded) siteStore.RollbackGenesisSite(site);
                if (siteBindingAdded)
                    daily.SpatialAuthority.RollbackGenesisTopologyBinding(
                        LocalTopologyOwnerKind.ExplorableSite, site.RuntimeId, ruinLocationId);
                if (cityBindingAdded)
                    daily.SpatialAuthority.RollbackGenesisTopologyBinding(
                        LocalTopologyOwnerKind.City, city.RuntimeId, cityLocationId);
                if (cityLocationAdded)
                    daily.SpatialAuthority.RollbackGenesisLocation(
                        cityLocationRecord, cityLocationRevisionAfterRegistration);
            }
            catch (Exception rollbackFailure)
            {
                connectedWorld = null;
                return Fail("Connected World private genesis rollback failed: " + rollbackFailure.Message, out diagnostic);
            }
            connectedWorld = null;
            return Fail("Connected World private genesis rejected: " + exception.Message, out diagnostic);
        }
    }

    private static LocalPlaceRuntime NewPlace(
        RuntimeIdAllocator idAllocator,
        string semanticId,
        string displayName,
        ConnectedWorldCoreLocalTopologyIdentityRegistry identities)
    {
        string runtimeId = idAllocator?.AllocateLocalPlaceId();
        if (!identities.IsRuntimeIdAvailable(runtimeId))
            throw new InvalidOperationException("Connected World local place identity collides with an existing Core identity.");
        return new LocalPlaceRuntime(runtimeId, displayName, semanticId: semanticId);
    }

    private static bool EnsureBinding(
        SpatialAuthorityStore authority,
        LocalTopologyOwnerKind ownerKind,
        string ownerRuntimeId,
        LocationId locationId,
        out bool added,
        out string diagnostic)
    {
        added = false;
        diagnostic = null;
        if (authority.TryGetTopologyBinding(ownerKind, ownerRuntimeId,
                out SpatialLocalTopologyBinding existing))
        {
            if (existing.LocationId == locationId) return true;
            return Fail("A Connected World owner already has a different P8 Location binding.", out diagnostic);
        }
        if (!authority.TryBindTopologyOwner(
                ownerKind, ownerRuntimeId, locationId, null,
                out SpatialAuthorityFailure failure))
            return Fail("Connected World could not bind its exact P8 Location: " + failure, out diagnostic);
        added = true;
        return true;
    }

    private static bool Fail(string message, out string diagnostic)
    {
        diagnostic = message;
        return false;
    }
}
