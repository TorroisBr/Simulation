using System;
using System.Collections.Generic;

/// <summary>
/// Connected World identity adapter. Existing City and P8 Location identities
/// remain owned by the selected Core identity index. Site and local graph
/// members belong to this separate nonpersistent profile census so Daily-v1's
/// exact-zero P12 owner sections are not mutated.
/// </summary>
internal sealed class ConnectedWorldCoreLocalTopologyIdentityRegistry : IConnectedWorldGenesisIdentityRegistry
{
    private readonly DailyV1RuntimeIdentityIndex coreIdentityIndex;
    private readonly IReadOnlyList<DailyV1CityRuntimeOwners> cities;
    private readonly ExplorableSiteStore sites;
    private readonly Dictionary<string, ExplorableSiteRuntime> registeredSites =
        new Dictionary<string, ExplorableSiteRuntime>(StringComparer.Ordinal);
    private readonly Dictionary<string, LocalPlaceRuntime> placesByRuntimeId =
        new Dictionary<string, LocalPlaceRuntime>(StringComparer.Ordinal);
    private readonly Dictionary<string, LocalTopologyConnectionRuntime> connectionsByRuntimeId =
        new Dictionary<string, LocalTopologyConnectionRuntime>(StringComparer.Ordinal);
    private long censusRevision;
    private bool connectedWorldWritesSealed;
    private ConnectedWorldTopologyRuntime connectedWorldSealOwner;
    private LocalTopologyStore.ConnectedWorldSealToken connectedWorldSealToken;

    internal ConnectedWorldCoreLocalTopologyIdentityRegistry(
        DailyV1RuntimeIdentityIndex coreIdentityIndex,
        IReadOnlyList<DailyV1CityRuntimeOwners> cities,
        ExplorableSiteStore sites)
    {
        this.coreIdentityIndex = coreIdentityIndex
            ?? throw new ArgumentNullException(nameof(coreIdentityIndex));
        this.cities = cities ?? throw new ArgumentNullException(nameof(cities));
        this.sites = sites ?? throw new ArgumentNullException(nameof(sites));
    }

    public long CensusRevision => censusRevision;
    public bool IsConnectedWorldWritesSealed => connectedWorldWritesSealed;

    public bool TrySealConnectedWorldWrites(
        ConnectedWorldTopologyRuntime owner,
        LocalTopologyStore.ConnectedWorldSealToken sealToken,
        out string diagnostic)
    {
        diagnostic = null;
        if (owner == null || sealToken == null || owner.IsPublished
            || !ReferenceEquals(owner.IdentityRegistry, this)
            || connectedWorldWritesSealed)
            return Fail("Connected World identity writes cannot be sealed for this owner.", out diagnostic);
        connectedWorldSealOwner = owner;
        connectedWorldSealToken = sealToken;
        connectedWorldWritesSealed = true;
        return true;
    }

    public void RollbackConnectedWorldSealForGenesisFailure(
        ConnectedWorldTopologyRuntime owner,
        LocalTopologyStore.ConnectedWorldSealToken sealToken)
    {
        if (!connectedWorldWritesSealed || owner == null || sealToken == null || owner.IsPublished
            || !ReferenceEquals(owner, connectedWorldSealOwner)
            || !ReferenceEquals(sealToken, connectedWorldSealToken)
            || !ReferenceEquals(owner.IdentityRegistry, this))
            throw new InvalidOperationException("There is no Connected World identity seal to roll back.");
        connectedWorldWritesSealed = false;
        connectedWorldSealOwner = null;
        connectedWorldSealToken = null;
    }
    public long CoreIdentityIndexRevision => coreIdentityIndex.CensusRevision;
    public object CensusOwnerIdentity => this;

    public bool IsRuntimeIdAvailable(string runtimeId) =>
        !string.IsNullOrWhiteSpace(runtimeId)
        && coreIdentityIndex.CanRegister(runtimeId)
        && !registeredSites.ContainsKey(runtimeId)
        && !placesByRuntimeId.ContainsKey(runtimeId)
        && !connectionsByRuntimeId.ContainsKey(runtimeId);

    internal bool TryRegisterExplorableSite(
        ExplorableSiteRuntime site,
        out string diagnostic)
    {
        diagnostic = null;
        if (connectedWorldWritesSealed || site == null || !IsRuntimeIdAvailable(site.RuntimeId)
            || sites.GetByRuntimeId(site.RuntimeId) != site
            || censusRevision == long.MaxValue)
            return Fail("Connected World site identity is invalid, uninstalled, duplicated, or exhausted.", out diagnostic);
        registeredSites.Add(site.RuntimeId, site);
        censusRevision++;
        return true;
    }

    bool IConnectedWorldGenesisIdentityRegistry.TryRegisterExplorableSite(
        ExplorableSiteRuntime site,
        out string diagnostic) => TryRegisterExplorableSite(site, out diagnostic);

    internal void RollbackGenesisExplorableSite(ExplorableSiteRuntime site)
    {
        if (connectedWorldWritesSealed) throw new InvalidOperationException("Connected World identity writes are sealed.");
        if (site == null
            || censusRevision <= 0
            || !registeredSites.TryGetValue(site.RuntimeId, out ExplorableSiteRuntime current)
            || !ReferenceEquals(site, current)
            || registeredSites.Count == 0)
            throw new InvalidOperationException("Connected World site identity rollback did not match the exact registered owner.");
        registeredSites.Remove(site.RuntimeId);
        censusRevision--;
    }

    void IConnectedWorldGenesisIdentityRegistry.RollbackGenesisExplorableSite(
        ExplorableSiteRuntime site) => RollbackGenesisExplorableSite(site);

    public bool TryRegisterLocalTopologyMembers(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections,
        out string diagnostic) =>
        RegisterMembers(localPlaces, localConnections, null, out diagnostic);

    public bool TryRegisterLocalTopologyMembersForP10Genesis(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections,
        Action<string> completedMutation,
        out string diagnostic) =>
        RegisterMembers(localPlaces, localConnections, completedMutation, out diagnostic);

    public bool RegisterLocalPlace(LocalPlaceRuntime localPlace) =>
        localPlace != null
        && RegisterMembers(new[] { localPlace }, Array.Empty<LocalTopologyConnectionRuntime>(), null, out _);

    public bool RegisterLocalConnection(LocalTopologyConnectionRuntime localConnection) =>
        localConnection != null
        && RegisterMembers(Array.Empty<LocalPlaceRuntime>(), new[] { localConnection }, null, out _);

    public void RollbackGenesisLocalTopologyMembers(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections)
    {
        if (connectedWorldWritesSealed) throw new InvalidOperationException("Connected World identity writes are sealed.");
        if (localPlaces == null || localConnections == null)
            throw new InvalidOperationException("Connected World rollback requires exact local-member lists.");
        int memberCount = checked(localPlaces.Count + localConnections.Count);
        if (memberCount == 0) return;
        if (censusRevision <= 0)
            throw new InvalidOperationException("Connected World census revision cannot roll back below zero.");

        foreach (LocalPlaceRuntime place in localPlaces)
            if (place == null
                || !placesByRuntimeId.TryGetValue(place.RuntimeId, out LocalPlaceRuntime current)
                || !ReferenceEquals(place, current))
                throw new InvalidOperationException("Connected World LocalPlace rollback did not match the exact registered object.");
        foreach (LocalTopologyConnectionRuntime connection in localConnections)
            if (connection == null
                || !connectionsByRuntimeId.TryGetValue(connection.RuntimeId, out LocalTopologyConnectionRuntime current)
                || !ReferenceEquals(connection, current))
                throw new InvalidOperationException("Connected World LocalConnection rollback did not match the exact registered object.");

        foreach (LocalPlaceRuntime place in localPlaces) placesByRuntimeId.Remove(place.RuntimeId);
        foreach (LocalTopologyConnectionRuntime connection in localConnections) connectionsByRuntimeId.Remove(connection.RuntimeId);
        censusRevision--;
    }

    public bool TryGetTopologyOwnerIdentity(
        LocalTopologyOwnerKind ownerKind,
        string runtimeId,
        out LocalTopologyRegisteredOwnerIdentity owner)
    {
        owner = null;
        if (string.IsNullOrWhiteSpace(runtimeId)) return false;
        if (ownerKind == LocalTopologyOwnerKind.City)
        {
            foreach (DailyV1CityRuntimeOwners city in cities)
                if (city != null
                    && string.Equals(city.RuntimeId, runtimeId, StringComparison.Ordinal)
                    && coreIdentityIndex.HasIdentity(runtimeId, DailyV1RuntimeIdentityKind.City)
                    && coreIdentityIndex.HasIdentity(city.LocationRuntimeId, DailyV1RuntimeIdentityKind.Location))
                {
                    owner = new LocalTopologyRegisteredOwnerIdentity(
                        LocalTopologyOwnerKind.City, city.RuntimeId, city.LocationRuntimeId);
                    return true;
                }
            return false;
        }

        if (ownerKind == LocalTopologyOwnerKind.ExplorableSite
            && registeredSites.TryGetValue(runtimeId, out ExplorableSiteRuntime site)
            && sites.TryGetByRuntimeId(runtimeId, out ExplorableSiteRuntime installed)
            && ReferenceEquals(site, installed))
        {
            owner = new LocalTopologyRegisteredOwnerIdentity(
                LocalTopologyOwnerKind.ExplorableSite, site.RuntimeId, site.Location.RuntimeId,
                site.SiteInstanceId, site.DefinitionId);
            return true;
        }
        return false;
    }

    public bool TryGetExplorableSiteWithoutLogging(string runtimeId, out ExplorableSiteRuntime site) =>
        registeredSites.TryGetValue(runtimeId ?? string.Empty, out site)
        && sites.TryGetByRuntimeId(runtimeId, out ExplorableSiteRuntime installed)
        && ReferenceEquals(site, installed);

    public bool TryGetLocalPlace(string runtimeId, out LocalPlaceRuntime place) =>
        placesByRuntimeId.TryGetValue(runtimeId ?? string.Empty, out place);

    public bool TryGetLocalConnection(
        string runtimeId,
        out LocalTopologyConnectionRuntime connection) =>
        connectionsByRuntimeId.TryGetValue(runtimeId ?? string.Empty, out connection);

    public bool HasExactConnectedWorldIdentityCensus(
        int cityCount,
        int siteCount,
        int localPlaceCount,
        int localConnectionCount) =>
        cityCount >= 0 && siteCount >= 0 && localPlaceCount >= 0 && localConnectionCount >= 0
        && cities.Count == cityCount
        && coreIdentityIndex.GetCardinality(DailyV1RuntimeIdentityKind.City) == cityCount
        && coreIdentityIndex.GetCardinality(DailyV1RuntimeIdentityKind.ExplorableSite) == 0
        && coreIdentityIndex.GetCardinality(DailyV1RuntimeIdentityKind.LocalPlace) == 0
        && coreIdentityIndex.GetCardinality(DailyV1RuntimeIdentityKind.LocalConnection) == 0
        && registeredSites.Count == siteCount && sites.Count == siteCount
        && placesByRuntimeId.Count == localPlaceCount
        && connectionsByRuntimeId.Count == localConnectionCount;

    private bool RegisterMembers(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections,
        Action<string> completedMutation,
        out string diagnostic)
    {
        diagnostic = null;
        if (connectedWorldWritesSealed) return Fail("Connected World identity writes are sealed.", out diagnostic);
        if (localPlaces == null || localConnections == null)
            return Fail("Connected World local-member lists are required.", out diagnostic);

        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (LocalPlaceRuntime place in localPlaces)
            if (place == null || !IsRuntimeIdAvailable(place.RuntimeId)
                || !ids.Add(place.RuntimeId) || placesByRuntimeId.ContainsKey(place.RuntimeId))
                return Fail("A Connected World LocalPlace id is invalid, duplicated, or already registered.", out diagnostic);
        foreach (LocalTopologyConnectionRuntime connection in localConnections)
            if (connection == null || !IsRuntimeIdAvailable(connection.RuntimeId)
                || !ids.Add(connection.RuntimeId) || connectionsByRuntimeId.ContainsKey(connection.RuntimeId))
                return Fail("A Connected World LocalConnection id is invalid, duplicated, or already registered.", out diagnostic);

        int memberCount = checked(localPlaces.Count + localConnections.Count);
        if (memberCount == 0) return true;
        if (censusRevision == long.MaxValue)
            return Fail("Connected World identity census revision is exhausted.", out diagnostic);

        int addedPlaces = 0;
        int addedConnections = 0;
        bool revisionAdvanced = false;
        try
        {
            for (int index = 0; index < localPlaces.Count; index++)
            {
                LocalPlaceRuntime place = localPlaces[index];
                placesByRuntimeId.Add(place.RuntimeId, place);
                addedPlaces++;
                completedMutation?.Invoke("ConnectedWorldIdentity.LocalPlace." + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            for (int index = 0; index < localConnections.Count; index++)
            {
                LocalTopologyConnectionRuntime connection = localConnections[index];
                connectionsByRuntimeId.Add(connection.RuntimeId, connection);
                addedConnections++;
                completedMutation?.Invoke("ConnectedWorldIdentity.LocalConnection." + index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            censusRevision++;
            revisionAdvanced = true;
            completedMutation?.Invoke("ConnectedWorldIdentity.CensusRevision");
            return true;
        }
        catch
        {
            if (revisionAdvanced) censusRevision--;
            for (int index = addedConnections - 1; index >= 0; index--)
                connectionsByRuntimeId.Remove(localConnections[index].RuntimeId);
            for (int index = addedPlaces - 1; index >= 0; index--)
                placesByRuntimeId.Remove(localPlaces[index].RuntimeId);
            throw;
        }
    }

    private static bool Fail(string message, out string diagnostic)
    {
        diagnostic = message;
        return false;
    }
}
