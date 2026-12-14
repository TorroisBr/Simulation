using System;

/// <summary>Immutable input pins for the first Connected World City + authored Ruin proof.</summary>
public sealed class ConnectedWorldTopologyGenesisBindings
{
    public string CityRuntimeId { get; }
    public LocationId CityLocationId { get; }
    public int ExpectedCityOwnerCount { get; }
    public string SiteRuntimeId { get; }
    public string SiteInstanceId { get; }
    public string SiteDefinitionId { get; }
    public LocationId SiteLocationId { get; }
    public string RuinEntrySemanticId { get; }
    public string RequiredInteriorSemanticId { get; }

    public ConnectedWorldTopologyGenesisBindings(
        string cityRuntimeId,
        LocationId cityLocationId,
        string siteRuntimeId,
        string siteInstanceId,
        string siteDefinitionId,
        LocationId siteLocationId,
        string ruinEntrySemanticId,
        string requiredInteriorSemanticId,
        int expectedCityOwnerCount)
    {
        if (string.IsNullOrWhiteSpace(cityRuntimeId) || string.IsNullOrWhiteSpace(siteRuntimeId)
            || string.Equals(cityRuntimeId, siteRuntimeId, StringComparison.Ordinal)
            || cityLocationId == null || siteLocationId == null
            || string.IsNullOrWhiteSpace(cityLocationId.Value) || string.IsNullOrWhiteSpace(siteLocationId.Value)
            || cityLocationId == siteLocationId || string.IsNullOrWhiteSpace(siteInstanceId)
            || string.IsNullOrWhiteSpace(siteDefinitionId)
            || string.IsNullOrWhiteSpace(ruinEntrySemanticId)
            || string.IsNullOrWhiteSpace(requiredInteriorSemanticId)
            || string.Equals(ruinEntrySemanticId, requiredInteriorSemanticId, StringComparison.Ordinal)
            || expectedCityOwnerCount < 1)
            throw new ArgumentException("Connected World genesis requires distinct exact City/Ruin owners and registered Locations.");
        CityRuntimeId = cityRuntimeId;
        CityLocationId = new LocationId(cityLocationId.Value);
        ExpectedCityOwnerCount = expectedCityOwnerCount;
        SiteRuntimeId = siteRuntimeId;
        SiteInstanceId = siteInstanceId;
        SiteDefinitionId = siteDefinitionId;
        SiteLocationId = new LocationId(siteLocationId.Value);
        RuinEntrySemanticId = ruinEntrySemanticId;
        RequiredInteriorSemanticId = requiredInteriorSemanticId;
    }

    public bool TryValidate(
        ILocalTopologyIdentityRegistry identityRegistry,
        LocalTopologyStore topologyStore,
        ExplorableSiteStore siteStore,
        SpatialAuthorityStore spatialAuthority,
        LegacySpatialAnchorBindingStore anchorBindings,
        out string diagnostic)
    {
        diagnostic = null;
        if (identityRegistry == null || topologyStore == null || siteStore == null
            || spatialAuthority == null || anchorBindings == null
            || !ReferenceEquals(anchorBindings.SpatialLocationLookup, spatialAuthority))
            return Fail("Connected World genesis validation requires the existing owner stores and P8 authority.", out diagnostic);
        if (topologyStore.Topologies.Count != 2
            || siteStore.Count != 1
            || !identityRegistry.HasExactConnectedWorldIdentityCensus(
                ExpectedCityOwnerCount, 1, CountPlaces(topologyStore), CountConnections(topologyStore)))
            return Fail("Connected World owner, topology-member, or identity census is not the exact admitted genesis set.", out diagnostic);

        if (!identityRegistry.TryGetTopologyOwnerIdentity(LocalTopologyOwnerKind.City, CityRuntimeId,
                out LocalTopologyRegisteredOwnerIdentity cityOwner)
            || cityOwner == null || cityOwner.OwnerKind != LocalTopologyOwnerKind.City
            || !string.Equals(cityOwner.RuntimeId, CityRuntimeId, StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(cityOwner.MacroLocationRuntimeId)
            || !identityRegistry.TryGetTopologyOwnerIdentity(LocalTopologyOwnerKind.ExplorableSite, SiteRuntimeId,
                out LocalTopologyRegisteredOwnerIdentity siteOwner)
            || siteOwner == null || siteOwner.OwnerKind != LocalTopologyOwnerKind.ExplorableSite
            || !string.Equals(siteOwner.RuntimeId, SiteRuntimeId, StringComparison.Ordinal)
            || !string.Equals(siteOwner.MacroLocationRuntimeId, SiteLocationId.Value, StringComparison.Ordinal)
            || !string.Equals(siteOwner.SiteInstanceId, SiteInstanceId, StringComparison.Ordinal)
            || !string.Equals(siteOwner.DefinitionId, SiteDefinitionId, StringComparison.Ordinal))
            return Fail("Connected World City or authored Ruin does not match the pinned installed owner identity.", out diagnostic);

        ExplorableSiteRuntime site = siteStore.GetByRuntimeId(SiteRuntimeId);
        if (site == null || !string.Equals(site.SiteInstanceId, SiteInstanceId, StringComparison.Ordinal)
            || !string.Equals(site.DefinitionId, SiteDefinitionId, StringComparison.Ordinal))
            return Fail("The authored Ruin is absent from the exact installed ExplorableSite owner.", out diagnostic);

        if (!IsRegisteredLocation(spatialAuthority, CityLocationId)
            || !IsRegisteredLocation(spatialAuthority, SiteLocationId))
            return Fail("A designated Connected World P8 Location or its anchor Hex is not registered.", out diagnostic);
        if (!spatialAuthority.TryGetTopologyBinding(LocalTopologyOwnerKind.City, CityRuntimeId,
                out SpatialLocalTopologyBinding cityBinding)
            || cityBinding.LocationId != CityLocationId
            || !spatialAuthority.TryGetTopologyBinding(LocalTopologyOwnerKind.ExplorableSite, SiteRuntimeId,
                out SpatialLocalTopologyBinding siteBinding)
            || siteBinding.LocationId != SiteLocationId)
            return Fail("A topology owner is missing its exact designated P8 owner-to-Location binding.", out diagnostic);

        SpatialAnchorBindingInvariantReport anchorReport = anchorBindings.ValidateInvariants(owner =>
            owner != null
            && owner.Kind == SpatialAnchorOwnerKind.ExplorableSite
            && string.Equals(owner.Value, SiteRuntimeId, StringComparison.Ordinal)
            && ReferenceEquals(siteStore.GetByRuntimeId(owner.Value), site)
            && identityRegistry.TryGetTopologyOwnerIdentity(
                LocalTopologyOwnerKind.ExplorableSite, owner.Value, out _));
        if (anchorReport == null || !anchorReport.IsValid
            || !anchorBindings.TryGet(new SpatialAnchorOwnerId(SpatialAnchorOwnerKind.City, CityRuntimeId),
                out LocationId cityAnchor)
            || cityAnchor != CityLocationId
            || !anchorBindings.TryGet(new SpatialAnchorOwnerId(SpatialAnchorOwnerKind.ExplorableSite, SiteRuntimeId),
                out LocationId siteAnchor)
            || siteAnchor != SiteLocationId)
            return Fail("Connected World typed City and Ruin anchors do not match their exact designated P8 Locations.", out diagnostic);

        if (!topologyStore.TryGetTopologyForOwner(CityRuntimeId, out LocalTopologyRuntime cityTopology)
            || cityTopology.Owner.OwnerKind != LocalTopologyOwnerKind.City
            || cityTopology.Owner.SemanticOwner != null
            || !topologyStore.TryGetTopologyForOwner(SiteRuntimeId, out LocalTopologyRuntime siteTopology)
            || siteTopology.Owner.OwnerKind != LocalTopologyOwnerKind.ExplorableSite
            || siteTopology.Owner.SemanticOwner == null
            || !string.Equals(siteTopology.Owner.SemanticOwner.SiteInstanceId, SiteInstanceId, StringComparison.Ordinal)
            || !string.Equals(siteTopology.Owner.SemanticOwner.DefinitionId, SiteDefinitionId, StringComparison.Ordinal)
            || siteTopology.Owner.SemanticOwner.LocationId != SiteLocationId
            || !cityTopology.TryValidate(out diagnostic)
            || !siteTopology.TryValidate(out diagnostic))
            return Fail(diagnostic ?? "Connected World topology owner binding does not match the exact genesis inputs.", out diagnostic);

        if (cityTopology.NodeCount != 0 || cityTopology.ConnectionCount != 0
            || siteTopology.EntryPoints.Count != 1
            || !string.Equals(siteTopology.EntryPoints[0].SemanticId, RuinEntrySemanticId, StringComparison.Ordinal)
            || !TryResolveSemanticPlace(siteTopology, RequiredInteriorSemanticId, out LocalPlaceRuntime requiredInterior)
            || !siteTopology.TryFindShortestPath(
                siteTopology.EntryPoints[0].RuntimeId,
                requiredInterior.RuntimeId,
                out LocalTopologyPath directedPath)
            || directedPath == null)
            return Fail("Connected World requires an empty City topology and directed authored Ruin entry-to-interior reachability.", out diagnostic);

        if (!topologyStore.TryValidateConnectedWorldMembership(
                CityRuntimeId, SiteRuntimeId, out diagnostic))
            return Fail(diagnostic ?? "Connected World topology membership does not exactly match the registered Core identity set.", out diagnostic);

        return true;
    }

    private static bool TryResolveSemanticPlace(
        LocalTopologyRuntime topology,
        string semanticId,
        out LocalPlaceRuntime place)
    {
        place = null;
        foreach (LocalPlaceRuntime candidate in topology.Places)
            if (candidate != null
                && string.Equals(candidate.SemanticId, semanticId, StringComparison.Ordinal))
            {
                if (place != null) return false;
                place = candidate;
            }
        return place != null;
    }

    internal static int CountPlaces(LocalTopologyStore store)
    {
        int count = 0;
        foreach (LocalTopologyRuntime topology in store.Topologies) count = checked(count + topology.NodeCount);
        return count;
    }

    internal static int CountConnections(LocalTopologyStore store)
    {
        int count = 0;
        foreach (LocalTopologyRuntime topology in store.Topologies) count = checked(count + topology.ConnectionCount);
        return count;
    }

    private static bool IsRegisteredLocation(SpatialAuthorityStore authority, LocationId id) =>
        authority.TryGet(id, out LocationRecord location)
        && location != null && authority.TryGet(location.AnchorHexId, out HexRecord anchor) && anchor != null;

    private static bool Fail(string message, out string diagnostic)
    {
        diagnostic = message;
        return false;
    }
}

/// <summary>
/// Immutable Core-owned scalar view copied only after a sealed Connected World
/// owner cut has been validated before and after the copy. Lab adapters may
/// encode these approved profile values; the private graph and witness stay in Core.
/// </summary>
public sealed class ConnectedWorldOwnerSnapshot
{
    public string CityRuntimeId { get; }
    public string CityLocationId { get; }
    public string SiteRuntimeId { get; }
    public string SiteInstanceId { get; }
    public string SiteDefinitionId { get; }
    public string SiteLocationId { get; }
    public string TopologyStamp { get; }

    internal ConnectedWorldOwnerSnapshot(
        ConnectedWorldTopologyGenesisBindings bindings,
        string topologyStamp)
    {
        if (bindings == null) throw new ArgumentNullException(nameof(bindings));
        CityRuntimeId = bindings.CityRuntimeId;
        CityLocationId = bindings.CityLocationId.Value;
        SiteRuntimeId = bindings.SiteRuntimeId;
        SiteInstanceId = bindings.SiteInstanceId;
        SiteDefinitionId = bindings.SiteDefinitionId;
        SiteLocationId = bindings.SiteLocationId.Value;
        TopologyStamp = topologyStamp;
    }
}

/// <summary>A live read-only owner for a completed simulation boundary.</summary>
internal interface ILocalTopologyCompletedCutIdentity
{
    bool IsCompleted { get; }
    long CompletedBoundary { get; }
    object OwnerIdentity { get; }
}

/// <summary>
/// Same-cut proof that a sealed Ruin graph, its installed owner, P8 binding, Core census,
/// and topology mutation epoch were coherent while copied.
/// </summary>
internal sealed class LocalTopologyOwnerCutWitness
{
    internal object CensusOwnerIdentity { get; }
    internal object BoundaryOwnerIdentity { get; }
    internal string CityRuntimeId { get; }
    internal string CityLocationId { get; }
    internal string SiteRuntimeId { get; }
    internal string SiteInstanceId { get; }
    internal string DefinitionId { get; }
    internal string SiteLocationId { get; }
    internal long CompletedBoundary { get; }
    internal long TopologyRevision { get; }
    internal long CensusRevision { get; }
    internal long CoreIdentityIndexRevision { get; }
    internal long AnchorRevision { get; }
    internal long SiteStoreRevision { get; }
    internal long SpatialAuthorityRevision { get; }
    internal long TopologyMutationEpoch { get; }
    internal string TopologyStamp { get; }

    internal LocalTopologyOwnerCutWitness(
        ConnectedWorldTopologyGenesisBindings bindings,
        long completedBoundary,
        long topologyRevision,
        long censusRevision,
        long coreIdentityIndexRevision,
        long anchorRevision,
        long siteStoreRevision,
        long spatialAuthorityRevision,
        long topologyMutationEpoch,
        object censusOwnerIdentity,
        object boundaryOwnerIdentity,
        string topologyStamp)
    {
        CityRuntimeId = bindings.CityRuntimeId;
        CityLocationId = bindings.CityLocationId.Value;
        SiteRuntimeId = bindings.SiteRuntimeId;
        SiteInstanceId = bindings.SiteInstanceId;
        DefinitionId = bindings.SiteDefinitionId;
        SiteLocationId = bindings.SiteLocationId.Value;
        CompletedBoundary = completedBoundary;
        TopologyRevision = topologyRevision;
        CensusRevision = censusRevision;
        CoreIdentityIndexRevision = coreIdentityIndexRevision;
        AnchorRevision = anchorRevision;
        SiteStoreRevision = siteStoreRevision;
        SpatialAuthorityRevision = spatialAuthorityRevision;
        TopologyMutationEpoch = topologyMutationEpoch;
        CensusOwnerIdentity = censusOwnerIdentity;
        BoundaryOwnerIdentity = boundaryOwnerIdentity;
        TopologyStamp = topologyStamp;
    }
}
