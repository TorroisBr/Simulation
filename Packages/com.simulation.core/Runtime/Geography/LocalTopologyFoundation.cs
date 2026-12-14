using System;
using System.Collections.Generic;

public enum LocalTopologyPublicationState
{
    Draft,
    Published
}

/// <summary>
/// Unity-independent projection used only when a City becomes a local-topology owner.
/// The owner identity and its already-established macro Location remain authoritative.
/// </summary>
public interface ILocalTopologyCityOwnerIdentity
{
    string RuntimeId { get; }
    string LocalTopologyMacroLocationRuntimeId { get; }
}

/// <summary>Stable definition identity consumed by the shared local-topology runtime.</summary>
public interface ILocalTopologyTypeDefinitionIdentity
{
    string DefinitionId { get; }
}

/// <summary>
/// Immutable Core value captured from an optional Unity definition reference.
/// The shared runtime retains only this identifier, never the source asset.
/// </summary>
[Serializable]
public sealed class LocalTopologyTypeDefinitionIdentity : ILocalTopologyTypeDefinitionIdentity
{
    private static readonly object Gate = new object();
    private static readonly Dictionary<string, LocalTopologyTypeDefinitionIdentity> Interned =
        new Dictionary<string, LocalTopologyTypeDefinitionIdentity>(StringComparer.Ordinal);

    public string DefinitionId { get; }

    private LocalTopologyTypeDefinitionIdentity(string definitionId)
    {
        DefinitionId = definitionId;
    }

    internal static LocalTopologyTypeDefinitionIdentity Capture(
        ILocalTopologyTypeDefinitionIdentity source)
    {
        if (source == null) return null;
        string definitionId = source.DefinitionId ?? string.Empty;
        lock (Gate)
        {
            if (!Interned.TryGetValue(definitionId, out LocalTopologyTypeDefinitionIdentity value))
            {
                value = new LocalTopologyTypeDefinitionIdentity(definitionId);
                Interned.Add(definitionId, value);
            }
            return value;
        }
    }
}

/// <summary>Detached owner facts returned by the Unity/Core identity adapter.</summary>
public sealed class LocalTopologyRegisteredOwnerIdentity
{
    public LocalTopologyOwnerKind OwnerKind { get; }
    public string RuntimeId { get; }
    public string MacroLocationRuntimeId { get; }
    public string SiteInstanceId { get; }
    public string DefinitionId { get; }

    public LocalTopologyRegisteredOwnerIdentity(
        LocalTopologyOwnerKind ownerKind,
        string runtimeId,
        string macroLocationRuntimeId,
        string siteInstanceId = null,
        string definitionId = null)
    {
        OwnerKind = ownerKind;
        RuntimeId = runtimeId;
        MacroLocationRuntimeId = macroLocationRuntimeId;
        SiteInstanceId = siteInstanceId;
        DefinitionId = definitionId;
    }
}

/// <summary>
/// Shared-Core copy of the established diagnostic stable-key grammar. Keep this
/// byte-for-byte compatible with WorldStateSnapshotValue.EncodeStableKey while
/// allowing the topology runtime to compile without Unity diagnostics sources.
/// </summary>
internal static class LocalTopologyStableKeyEncoding
{
    internal static string Encode(params string[] components)
    {
        if (components == null) return "-1:";
        var result = new System.Text.StringBuilder();
        foreach (string component in components)
        {
            if (component == null)
            {
                result.Append("-1:");
            }
            else
            {
                result.Append(component.Length.ToString(System.Globalization.CultureInfo.InvariantCulture))
                    .Append(':')
                    .Append(component);
            }
        }
        return result.ToString();
    }
}

/// <summary>
/// Minimal Unity boundary used by the shared Core topology authority. Implementations
/// register topology member identities atomically and resolve existing world owners.
/// </summary>
public interface ILocalTopologyIdentityRegistry
{
    bool IsRuntimeIdAvailable(string runtimeId);
    bool TryRegisterLocalTopologyMembers(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections,
        out string diagnostic);
    bool TryRegisterLocalTopologyMembersForP10Genesis(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections,
        Action<string> completedMutation,
        out string diagnostic);
    bool RegisterLocalPlace(LocalPlaceRuntime localPlace);
    bool RegisterLocalConnection(LocalTopologyConnectionRuntime localConnection);
    void RollbackGenesisLocalTopologyMembers(
        IReadOnlyList<LocalPlaceRuntime> localPlaces,
        IReadOnlyList<LocalTopologyConnectionRuntime> localConnections);
    bool TryGetTopologyOwnerIdentity(
        LocalTopologyOwnerKind ownerKind,
        string runtimeId,
        out LocalTopologyRegisteredOwnerIdentity owner);
    bool TryGetExplorableSiteWithoutLogging(string runtimeId, out ExplorableSiteRuntime site);
    bool TryGetLocalPlace(string runtimeId, out LocalPlaceRuntime place);
    bool TryGetLocalConnection(string runtimeId, out LocalTopologyConnectionRuntime connection);
    bool HasExactConnectedWorldIdentityCensus(
        int cityCount, int siteCount, int localPlaceCount, int localConnectionCount);
    long CensusRevision { get; }
    long CoreIdentityIndexRevision { get; }
    object CensusOwnerIdentity { get; }
}

/// <summary>
/// Stable semantic identity for a site-owned local topology. Runtime handles
/// are deliberately absent so the same owner survives different allocation
/// orders.
/// </summary>
[Serializable]
public sealed class LocalTopologySemanticOwnerReference : IEquatable<LocalTopologySemanticOwnerReference>
{
    public string SiteInstanceId { get; }
    public string LegacyDefinitionId { get; }
    public string DefinitionId { get; }
    public LocationId LocationId { get; }
    public string StableKey => LocalTopologyStableKeyEncoding.Encode(
        "local-topology/site-owner/v1", LegacyDefinitionId ?? SiteInstanceId, LocationId?.Value);

    /// <summary>Compatibility constructor: a DefinitionId is mapped through the one-instance P10-A adapter.</summary>
    public LocalTopologySemanticOwnerReference(string legacyDefinitionId, LocationId locationId)
        : this(CreateP10ALegacySiteInstanceId(legacyDefinitionId), locationId, legacyDefinitionId, legacyDefinitionId)
    {
    }

    private LocalTopologySemanticOwnerReference(
        string siteInstanceId, LocationId locationId, string legacyDefinitionId, string definitionId)
    {
        if (string.IsNullOrWhiteSpace(siteInstanceId))
            throw new ArgumentException("A semantic local-topology owner requires a stable SiteInstanceId.", nameof(siteInstanceId));
        if (locationId == null || string.IsNullOrWhiteSpace(locationId.Value))
            throw new ArgumentException("A semantic local-topology owner requires a canonical LocationId.", nameof(locationId));
        SiteInstanceId = siteInstanceId;
        LegacyDefinitionId = legacyDefinitionId;
        DefinitionId = definitionId;
        LocationId = new LocationId(locationId.Value);
    }

    public static LocalTopologySemanticOwnerReference ForSiteInstanceId(
        string siteInstanceId, LocationId locationId, string definitionId = null) =>
        new LocalTopologySemanticOwnerReference(siteInstanceId, locationId, null, definitionId);

    public static LocalTopologySemanticOwnerReference ForP10ALegacy(string definitionId, LocationId locationId) =>
        new LocalTopologySemanticOwnerReference(definitionId, locationId);

    public static string CreateP10ALegacySiteInstanceId(string definitionId)
    {
        if (string.IsNullOrWhiteSpace(definitionId))
            throw new ArgumentException("P10-A compatibility requires a stable DefinitionId.", nameof(definitionId));
        return "site-p10a-legacy-" + definitionId;
    }

    public bool Equals(LocalTopologySemanticOwnerReference other) => other != null
        && string.Equals(SiteInstanceId, other.SiteInstanceId, StringComparison.Ordinal)
        && LocationId == other.LocationId;
    public override bool Equals(object obj) => Equals(obj as LocalTopologySemanticOwnerReference);
    public override int GetHashCode() => (StringComparer.Ordinal.GetHashCode(SiteInstanceId) * 397)
        ^ (LocationId?.GetHashCode() ?? 0);
}
[Serializable]
public sealed class LocalTopologyOwnerReference : ISpatialTopologyOwnerIdentity
{
    private readonly string ownerRuntimeId;
    private readonly LocalTopologyOwnerKind ownerKind;
    private readonly string macroLocationRuntimeId;
    private readonly LocalTopologySemanticOwnerReference semanticOwner;

    public string OwnerRuntimeId => ownerRuntimeId;
    public LocalTopologyOwnerKind OwnerKind => ownerKind;
    public string MacroLocationRuntimeId => macroLocationRuntimeId;
    public LocalTopologySemanticOwnerReference SemanticOwner => semanticOwner;

    public LocalTopologyOwnerReference(
        string ownerRuntimeId,
        LocalTopologyOwnerKind ownerKind,
        string macroLocationRuntimeId)
        : this(ownerRuntimeId, ownerKind, macroLocationRuntimeId, null)
    {
    }

    public LocalTopologyOwnerReference(
        string ownerRuntimeId,
        LocalTopologyOwnerKind ownerKind,
        string macroLocationRuntimeId,
        LocalTopologySemanticOwnerReference semanticOwner)
    {
        if (string.IsNullOrWhiteSpace(ownerRuntimeId) == true)
        {
            throw new ArgumentException("Local topology owners require a non-empty owner RuntimeId.", nameof(ownerRuntimeId));
        }

        if (Enum.IsDefined(typeof(LocalTopologyOwnerKind), ownerKind) == false)
        {
            throw new ArgumentOutOfRangeException(nameof(ownerKind));
        }

        if (string.IsNullOrWhiteSpace(macroLocationRuntimeId) == true)
        {
            throw new ArgumentException("Local topology owners require a non-empty macro location RuntimeId.", nameof(macroLocationRuntimeId));
        }

        this.ownerRuntimeId = ownerRuntimeId;
        this.ownerKind = ownerKind;
        this.macroLocationRuntimeId = macroLocationRuntimeId;
        if (semanticOwner != null && ownerKind != LocalTopologyOwnerKind.ExplorableSite)
            throw new ArgumentException("Only an ExplorableSite topology can carry a semantic site owner.", nameof(semanticOwner));
        this.semanticOwner = semanticOwner;
    }

    public static LocalTopologyOwnerReference ForCity(ILocalTopologyCityOwnerIdentity cityRuntime)
    {
        if (cityRuntime == null)
        {
            throw new ArgumentNullException(nameof(cityRuntime));
        }

        return new LocalTopologyOwnerReference(
            cityRuntime.RuntimeId,
            LocalTopologyOwnerKind.City,
            cityRuntime.LocalTopologyMacroLocationRuntimeId);
    }

    public static LocalTopologyOwnerReference ForExplorableSite(ExplorableSiteRuntime siteRuntime)
    {
        if (siteRuntime == null)
        {
            throw new ArgumentNullException(nameof(siteRuntime));
        }

        return new LocalTopologyOwnerReference(
            siteRuntime.RuntimeId,
            LocalTopologyOwnerKind.ExplorableSite,
            siteRuntime.Location?.RuntimeId);
    }

    public static LocalTopologyOwnerReference ForSemanticExplorableSite(
        ExplorableSiteRuntime siteRuntime,
        LocationId canonicalLocationId)
    {
        if (siteRuntime == null) throw new ArgumentNullException(nameof(siteRuntime));
        return new LocalTopologyOwnerReference(
            siteRuntime.RuntimeId,
            LocalTopologyOwnerKind.ExplorableSite,
            siteRuntime.Location?.RuntimeId,
            siteRuntime.SiteInstanceId == LocalTopologySemanticOwnerReference.CreateP10ALegacySiteInstanceId(siteRuntime.DefinitionId)
                ? LocalTopologySemanticOwnerReference.ForP10ALegacy(siteRuntime.DefinitionId, canonicalLocationId)
                : LocalTopologySemanticOwnerReference.ForSiteInstanceId(
                    siteRuntime.SiteInstanceId, canonicalLocationId, siteRuntime.DefinitionId));
    }
}

[Serializable]
public sealed class LocalPlaceRuntime
{
    private readonly string runtimeId;
    private readonly string displayName;
    private readonly LocalTopologyTypeDefinitionIdentity typeDefinition;
    private readonly string semanticId;
    private LocalTopologyRuntime owningTopology;
    private LocalPlaceRuntime parent;

    public string RuntimeId => runtimeId;
    public string DisplayName => displayName;
    public ILocalTopologyTypeDefinitionIdentity TypeDefinition => typeDefinition;
    public string TypeDefinitionId => typeDefinition != null ? typeDefinition.DefinitionId : string.Empty;
    public string SemanticId => semanticId;
    public LocalPlaceRuntime Parent => parent;
    public LocalTopologyRuntime OwningTopology => owningTopology;

    public LocalPlaceRuntime(
        string runtimeId,
        string displayName = null,
        ILocalTopologyTypeDefinitionIdentity typeDefinition = null,
        string semanticId = null)
    {
        if (string.IsNullOrWhiteSpace(runtimeId) == true)
        {
            throw new ArgumentException("LocalPlaceRuntime requires a non-empty RuntimeId.", nameof(runtimeId));
        }

        this.runtimeId = runtimeId;
        this.displayName = displayName ?? string.Empty;
        this.typeDefinition = LocalTopologyTypeDefinitionIdentity.Capture(typeDefinition);
        this.semanticId = semanticId;
    }

    public LocalPlaceRuntime(
        RuntimeIdAllocator idAllocator,
        string displayName = null,
        ILocalTopologyTypeDefinitionIdentity typeDefinition = null,
        string semanticId = null)
        : this(
            (idAllocator ?? throw new ArgumentNullException(nameof(idAllocator))).AllocateLocalPlaceId(),
            displayName,
            typeDefinition,
            semanticId)
    {
    }

    internal bool AttachToTopology(LocalTopologyRuntime topology)
    {
        if (topology == null || (owningTopology != null && owningTopology != topology) == true)
        {
            return false;
        }

        owningTopology = topology;
        return true;
    }

    internal void SetParentReference(LocalPlaceRuntime parent)
    {
        this.parent = parent;
    }
}

[Serializable]
public sealed class LocalTopologyConnectionRuntime
{
    private readonly string runtimeId;
    private readonly LocalPlaceRuntime origin;
    private readonly LocalPlaceRuntime destination;
    private readonly float traversalCost;
    private readonly LocalTopologyTypeDefinitionIdentity typeDefinition;
    private readonly string semanticId;
    private LocalTopologyRuntime owningTopology;

    public string RuntimeId => runtimeId;
    public LocalPlaceRuntime Origin => origin;
    public LocalPlaceRuntime Destination => destination;
    public float TraversalCost => traversalCost;
    public ILocalTopologyTypeDefinitionIdentity TypeDefinition => typeDefinition;
    public string TypeDefinitionId => typeDefinition != null ? typeDefinition.DefinitionId : string.Empty;
    public string SemanticId => semanticId;
    public LocalTopologyRuntime OwningTopology => owningTopology;

    public LocalTopologyConnectionRuntime(
        string runtimeId,
        LocalPlaceRuntime origin,
        LocalPlaceRuntime destination,
        float traversalCost,
        ILocalTopologyTypeDefinitionIdentity typeDefinition = null,
        string semanticId = null)
    {
        if (string.IsNullOrWhiteSpace(runtimeId) == true)
        {
            throw new ArgumentException("LocalTopologyConnectionRuntime requires a non-empty RuntimeId.", nameof(runtimeId));
        }

        if (origin == null)
        {
            throw new ArgumentNullException(nameof(origin));
        }

        if (destination == null)
        {
            throw new ArgumentNullException(nameof(destination));
        }

        if (origin == destination)
        {
            throw new ArgumentException("Local topology connections cannot connect a place to itself.", nameof(destination));
        }

        if (IsValidTraversalCost(traversalCost) == false)
        {
            throw new ArgumentOutOfRangeException(nameof(traversalCost));
        }

        this.runtimeId = runtimeId;
        this.origin = origin;
        this.destination = destination;
        this.traversalCost = traversalCost;
        this.typeDefinition = LocalTopologyTypeDefinitionIdentity.Capture(typeDefinition);
        this.semanticId = semanticId;
    }

    public LocalTopologyConnectionRuntime(
        RuntimeIdAllocator idAllocator,
        LocalPlaceRuntime origin,
        LocalPlaceRuntime destination,
        float traversalCost,
        ILocalTopologyTypeDefinitionIdentity typeDefinition = null,
        string semanticId = null)
        : this(
            (idAllocator ?? throw new ArgumentNullException(nameof(idAllocator))).AllocateLocalConnectionId(),
            origin,
            destination,
            traversalCost,
            typeDefinition,
            semanticId)
    {
    }

    public static bool IsValidTraversalCost(float value)
    {
        return value > 0f && float.IsNaN(value) == false && float.IsInfinity(value) == false;
    }

    internal bool AttachToTopology(LocalTopologyRuntime topology)
    {
        if (topology == null || (owningTopology != null && owningTopology != topology) == true)
        {
            return false;
        }

        owningTopology = topology;
        return true;
    }
}

public sealed class LocalTopologyRuntime
{
    private readonly LocalTopologyOwnerReference owner;
    private readonly ILocalTopologyIdentityRegistry identityRegistry;
    private LocalTopologyPublicationState publicationState = LocalTopologyPublicationState.Draft;
    private long revision;
    private bool mutationSealed;
    private readonly List<LocalPlaceRuntime> places = new List<LocalPlaceRuntime>();
    private readonly List<LocalTopologyConnectionRuntime> connections = new List<LocalTopologyConnectionRuntime>();
    private readonly List<LocalPlaceRuntime> entryPoints = new List<LocalPlaceRuntime>();
    private readonly Dictionary<string, LocalPlaceRuntime> placesByRuntimeId =
        new Dictionary<string, LocalPlaceRuntime>(StringComparer.Ordinal);
    private readonly Dictionary<string, LocalTopologyConnectionRuntime> connectionsByRuntimeId =
        new Dictionary<string, LocalTopologyConnectionRuntime>(StringComparer.Ordinal);
    private readonly Dictionary<LocalPlaceRuntime, List<LocalPlaceRuntime>> childrenByParent =
        new Dictionary<LocalPlaceRuntime, List<LocalPlaceRuntime>>();
    private readonly Dictionary<LocalPlaceRuntime, List<LocalTopologyConnectionRuntime>> outgoingConnections =
        new Dictionary<LocalPlaceRuntime, List<LocalTopologyConnectionRuntime>>();

    public LocalTopologyOwnerReference Owner => owner;
    public LocalTopologyPublicationState PublicationState => publicationState;
    public bool IsPublished => publicationState == LocalTopologyPublicationState.Published;
    public long Revision => revision;
    public bool IsMutationSealed => mutationSealed;
    public IReadOnlyList<LocalPlaceRuntime> Places => places.AsReadOnly();
    public IReadOnlyList<LocalTopologyConnectionRuntime> Connections => connections.AsReadOnly();
    public IReadOnlyList<LocalPlaceRuntime> EntryPoints => entryPoints.AsReadOnly();
    public int NodeCount => places.Count;
    public int ConnectionCount => connections.Count;
    public int EntryPointCount => entryPoints.Count;
    public int MaxDepth
    {
        get
        {
            int maxDepth = 0;
            foreach (LocalPlaceRuntime place in places)
            {
                maxDepth = Math.Max(maxDepth, GetDepth(place));
            }

            return maxDepth;
        }
    }

    internal ILocalTopologyIdentityRegistry IdentityRegistry => identityRegistry;

    internal void MarkPublished()
    {
        publicationState = LocalTopologyPublicationState.Published;
    }

    internal void MarkDraftAfterGenesisRollback()
    {
        if (!IsPublished) throw new InvalidOperationException("Only a published topology can be returned to draft after rollback.");
        publicationState = LocalTopologyPublicationState.Draft;
    }

    internal bool CanAdvanceRevision => revision < long.MaxValue;
    internal void MarkMutationSealed() => mutationSealed = true;
    internal void MarkUnsealedForGenesisRollback()
    {
        if (!IsPublished || !mutationSealed)
            throw new InvalidOperationException("Only a published, sealed topology can be restored during genesis rollback.");
        mutationSealed = false;
    }

    public LocalTopologyRuntime(
        LocalTopologyOwnerReference owner,
        ILocalTopologyIdentityRegistry identityRegistry = null)
    {
        this.owner = owner ?? throw new ArgumentNullException(nameof(owner));
        this.identityRegistry = identityRegistry;
    }

    public bool AddPlace(
        LocalPlaceRuntime place,
        LocalPlaceRuntime parent = null,
        bool isEntryPoint = false)
    {
        if (IsPublished == true || mutationSealed || !CanAdvanceRevision
            || CanAddPlace(place, parent, out _) == false)
        {
            return false;
        }

        AddPlaceFromValidatedMutation(place, parent, isEntryPoint);
        return true;
    }

    internal bool CanAddPlace(
        LocalPlaceRuntime place,
        LocalPlaceRuntime parent,
        out string diagnostic)
    {
        diagnostic = null;

        if (place == null)
        {
            diagnostic = "LocalPlace is null.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(place.RuntimeId) == true)
        {
            diagnostic = "LocalPlace RuntimeId is empty.";
            return false;
        }

        if (places.Contains(place) == true)
        {
            diagnostic = "LocalPlace already belongs to this topology.";
            return false;
        }

        if (placesByRuntimeId.ContainsKey(place.RuntimeId) == true)
        {
            diagnostic = $"LocalPlace RuntimeId '{place.RuntimeId}' already belongs to this topology.";
            return false;
        }

        if (place.OwningTopology != null)
        {
            diagnostic = "LocalPlace already belongs to a topology.";
            return false;
        }

        if (parent == place)
        {
            diagnostic = "A LocalPlace cannot be its own parent.";
            return false;
        }

        if (parent != null && ContainsPlace(parent) == false)
        {
            diagnostic = "The parent LocalPlace must belong to this topology.";
            return false;
        }

        return true;
    }

    internal void AddPlaceFromValidatedMutation(
        LocalPlaceRuntime place,
        LocalPlaceRuntime parent,
        bool isEntryPoint)
    {
        if (place.AttachToTopology(this) == false)
        {
            throw new InvalidOperationException("Validated LocalPlace could not attach to its topology.");
        }

        places.Add(place);
        placesByRuntimeId.Add(place.RuntimeId, place);
        childrenByParent.Add(place, new List<LocalPlaceRuntime>());
        outgoingConnections.Add(place, new List<LocalTopologyConnectionRuntime>());

        if (parent != null)
        {
            place.SetParentReference(parent);
            childrenByParent[parent].Add(place);
        }

        if (isEntryPoint == true)
        {
            entryPoints.Add(place);
        }

        revision++;
    }

    public bool TrySetParent(
        LocalPlaceRuntime place,
        LocalPlaceRuntime parent,
        out string diagnostic)
    {
        diagnostic = null;

        if (IsPublished || mutationSealed || ContainsPlace(place) == false)
        {
            diagnostic = IsPublished
                ? "Published local topology cannot be mutated directly."
                : "The child LocalPlace must belong to this topology.";
            return false;
        }

        if (parent == place)
        {
            diagnostic = "A LocalPlace cannot be its own parent.";
            return false;
        }

        if (parent != null && ContainsPlace(parent) == false)
        {
            diagnostic = "The parent LocalPlace must belong to this topology.";
            return false;
        }

        if (WouldCreateCycle(place, parent) == true)
        {
            diagnostic = "The requested LocalPlace parent would create a hierarchy cycle.";
            return false;
        }

        LocalPlaceRuntime previousParent = place.Parent;
        if (previousParent == parent)
        {
            return true;
        }

        if (!CanAdvanceRevision)
        {
            diagnostic = "Local topology revision is exhausted.";
            return false;
        }

        if (previousParent != null)
        {
            childrenByParent[previousParent].Remove(place);
        }

        place.SetParentReference(parent);

        if (parent != null)
        {
            childrenByParent[parent].Add(place);
        }

        revision++;

        return true;
    }

    public bool AddEntryPoint(LocalPlaceRuntime place)
    {
        if (IsPublished || mutationSealed || !CanAdvanceRevision
            || ContainsPlace(place) == false || entryPoints.Contains(place) == true)
        {
            return false;
        }

        entryPoints.Add(place);
        revision++;
        return true;
    }

    public bool AddConnection(LocalTopologyConnectionRuntime connection)
    {
        if (IsPublished == true || mutationSealed || !CanAdvanceRevision
            || CanAddConnection(connection, out _) == false)
        {
            return false;
        }

        AddConnectionFromValidatedMutation(connection);
        return true;
    }

    internal bool CanAddConnection(
        LocalTopologyConnectionRuntime connection,
        out string diagnostic)
    {
        diagnostic = null;

        if (connection == null)
        {
            diagnostic = "LocalConnection is null.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(connection.RuntimeId) == true)
        {
            diagnostic = "LocalConnection RuntimeId is empty.";
            return false;
        }

        if (connections.Contains(connection) == true)
        {
            diagnostic = "LocalConnection already belongs to this topology.";
            return false;
        }

        if (connectionsByRuntimeId.ContainsKey(connection.RuntimeId) == true)
        {
            diagnostic = $"LocalConnection RuntimeId '{connection.RuntimeId}' already belongs to this topology.";
            return false;
        }

        if (connection.Origin == connection.Destination)
        {
            diagnostic = "LocalConnection cannot connect a place to itself.";
            return false;
        }

        if (ContainsPlace(connection.Origin) == false)
        {
            diagnostic = "The LocalConnection origin must belong to this topology.";
            return false;
        }

        if (ContainsPlace(connection.Destination) == false)
        {
            diagnostic = "The LocalConnection destination must belong to this topology.";
            return false;
        }

        if (LocalTopologyConnectionRuntime.IsValidTraversalCost(connection.TraversalCost) == false)
        {
            diagnostic = "LocalConnection traversal cost is invalid.";
            return false;
        }

        if (connection.OwningTopology != null)
        {
            diagnostic = "LocalConnection already belongs to a topology.";
            return false;
        }

        return true;
    }

    internal void AddConnectionFromValidatedMutation(LocalTopologyConnectionRuntime connection)
    {
        if (connection.AttachToTopology(this) == false)
        {
            throw new InvalidOperationException("Validated LocalConnection could not attach to its topology.");
        }

        connections.Add(connection);
        connectionsByRuntimeId.Add(connection.RuntimeId, connection);
        outgoingConnections[connection.Origin].Add(connection);
        revision++;
    }

    public bool ContainsPlace(LocalPlaceRuntime place)
    {
        return place != null
            && place.OwningTopology == this
            && places.Contains(place);
    }

    public bool ContainsPlace(string runtimeId)
    {
        return string.IsNullOrWhiteSpace(runtimeId) == false
            && placesByRuntimeId.ContainsKey(runtimeId);
    }

    public bool ContainsConnection(LocalTopologyConnectionRuntime connection)
    {
        return connection != null
            && connection.OwningTopology == this
            && connections.Contains(connection);
    }

    public bool TryGetPlace(string runtimeId, out LocalPlaceRuntime place)
    {
        if (string.IsNullOrWhiteSpace(runtimeId) == false
            && placesByRuntimeId.TryGetValue(runtimeId, out place) == true)
        {
            return true;
        }

        place = null;
        return false;
    }

    public bool TryGetConnection(string runtimeId, out LocalTopologyConnectionRuntime connection)
    {
        if (string.IsNullOrWhiteSpace(runtimeId) == false
            && connectionsByRuntimeId.TryGetValue(runtimeId, out connection) == true)
        {
            return true;
        }

        connection = null;
        return false;
    }

    public LocalPlaceRuntime GetParent(LocalPlaceRuntime place)
    {
        return ContainsPlace(place) == true ? place.Parent : null;
    }

    public IReadOnlyList<LocalPlaceRuntime> GetChildren(LocalPlaceRuntime parent)
    {
        if (ContainsPlace(parent) == true && childrenByParent.TryGetValue(parent, out List<LocalPlaceRuntime> children) == true)
        {
            return children.AsReadOnly();
        }

        return Array.Empty<LocalPlaceRuntime>();
    }

    public IReadOnlyList<LocalPlaceRuntime> GetAncestors(LocalPlaceRuntime place)
    {
        List<LocalPlaceRuntime> ancestors = new List<LocalPlaceRuntime>();

        if (ContainsPlace(place) == false)
        {
            return ancestors.AsReadOnly();
        }

        HashSet<LocalPlaceRuntime> visited = new HashSet<LocalPlaceRuntime>();
        LocalPlaceRuntime current = place.Parent;
        while (current != null && visited.Add(current) == true)
        {
            ancestors.Add(current);
            current = current.Parent;
        }

        return ancestors.AsReadOnly();
    }

    public int GetDepth(LocalPlaceRuntime place)
    {
        if (ContainsPlace(place) == false)
        {
            return -1;
        }

        int depth = 0;
        HashSet<LocalPlaceRuntime> visited = new HashSet<LocalPlaceRuntime>();
        LocalPlaceRuntime current = place.Parent;
        while (current != null && visited.Add(current) == true)
        {
            depth++;
            current = current.Parent;
        }

        return current == null ? depth : -1;
    }

    public bool IsDescendantOf(LocalPlaceRuntime descendant, LocalPlaceRuntime ancestor)
    {
        if (ContainsPlace(descendant) == false || ContainsPlace(ancestor) == false || descendant == ancestor)
        {
            return false;
        }

        LocalPlaceRuntime current = descendant.Parent;
        HashSet<LocalPlaceRuntime> visited = new HashSet<LocalPlaceRuntime>();
        while (current != null && visited.Add(current) == true)
        {
            if (current == ancestor)
            {
                return true;
            }

            current = current.Parent;
        }

        return false;
    }

    public bool IsEntryPoint(LocalPlaceRuntime place)
    {
        return ContainsPlace(place) == true && entryPoints.Contains(place);
    }

    public IReadOnlyList<LocalTopologyConnectionRuntime> GetOutgoingConnections(LocalPlaceRuntime origin)
    {
        if (ContainsPlace(origin) == true
            && outgoingConnections.TryGetValue(origin, out List<LocalTopologyConnectionRuntime> outgoing) == true)
        {
            return outgoing.AsReadOnly();
        }

        return Array.Empty<LocalTopologyConnectionRuntime>();
    }

    public bool TryFindShortestPath(
        string startLocalPlaceRuntimeId,
        string targetLocalPlaceRuntimeId,
        out LocalTopologyPath path)
    {
        path = null;

        if (TryGetPlace(startLocalPlaceRuntimeId, out LocalPlaceRuntime start) == false
            || TryGetPlace(targetLocalPlaceRuntimeId, out LocalPlaceRuntime target) == false)
        {
            return false;
        }

        if (start == target)
        {
            path = new LocalTopologyPath(
                start.RuntimeId,
                target.RuntimeId,
                new[] { start.RuntimeId },
                Array.Empty<string>(),
                0f);
            return true;
        }

        Dictionary<string, float> distances = new Dictionary<string, float>(StringComparer.Ordinal);
        Dictionary<string, string> previousPlaceRuntimeIds = new Dictionary<string, string>(StringComparer.Ordinal);
        Dictionary<string, string> previousConnectionRuntimeIds = new Dictionary<string, string>(StringComparer.Ordinal);
        HashSet<string> settledPlaceRuntimeIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (LocalPlaceRuntime place in places)
        {
            distances.Add(place.RuntimeId, float.PositiveInfinity);
        }

        distances[start.RuntimeId] = 0f;

        while (true)
        {
            LocalPlaceRuntime current = SelectNextUnsettledPlace(distances, settledPlaceRuntimeIds);
            if (current == null)
            {
                break;
            }

            settledPlaceRuntimeIds.Add(current.RuntimeId);
            if (current == target)
            {
                break;
            }

            foreach (LocalTopologyConnectionRuntime connection in GetOutgoingConnections(current))
            {
                if (connection == null || settledPlaceRuntimeIds.Contains(connection.Destination.RuntimeId) == true)
                {
                    continue;
                }

                float candidateDistance = distances[current.RuntimeId] + connection.TraversalCost;
                if (float.IsInfinity(candidateDistance) == true
                    || candidateDistance >= distances[connection.Destination.RuntimeId])
                {
                    continue;
                }

                distances[connection.Destination.RuntimeId] = candidateDistance;
                previousPlaceRuntimeIds[connection.Destination.RuntimeId] = current.RuntimeId;
                previousConnectionRuntimeIds[connection.Destination.RuntimeId] = connection.RuntimeId;
            }
        }

        if (float.IsInfinity(distances[target.RuntimeId]) == true)
        {
            return false;
        }

        List<string> reversePlaceRuntimeIds = new List<string>();
        List<string> reverseConnectionRuntimeIds = new List<string>();
        string currentRuntimeId = target.RuntimeId;
        reversePlaceRuntimeIds.Add(currentRuntimeId);

        while (string.Equals(currentRuntimeId, start.RuntimeId, StringComparison.Ordinal) == false)
        {
            if (previousPlaceRuntimeIds.TryGetValue(currentRuntimeId, out string previousPlaceRuntimeId) == false
                || previousConnectionRuntimeIds.TryGetValue(currentRuntimeId, out string previousConnectionRuntimeId) == false)
            {
                return false;
            }

            reverseConnectionRuntimeIds.Add(previousConnectionRuntimeId);
            currentRuntimeId = previousPlaceRuntimeId;
            reversePlaceRuntimeIds.Add(currentRuntimeId);
        }

        reversePlaceRuntimeIds.Reverse();
        reverseConnectionRuntimeIds.Reverse();
        path = new LocalTopologyPath(
            start.RuntimeId,
            target.RuntimeId,
            reversePlaceRuntimeIds,
            reverseConnectionRuntimeIds,
            distances[target.RuntimeId]);
        return true;
    }

    public bool TryValidate(out string diagnostic)
    {
        return TryValidate(validateRegisteredOwner: true, out diagnostic);
    }

    internal bool TryValidateStructure(out string diagnostic)
    {
        return TryValidate(validateRegisteredOwner: false, out diagnostic);
    }

    private bool TryValidate(bool validateRegisteredOwner, out string diagnostic)
    {
        diagnostic = null;

        if (owner == null
            || Enum.IsDefined(typeof(LocalTopologyOwnerKind), owner.OwnerKind) == false
            || string.IsNullOrWhiteSpace(owner.OwnerRuntimeId) == true
            || string.IsNullOrWhiteSpace(owner.MacroLocationRuntimeId) == true)
        {
            diagnostic = "Local topology owner reference is invalid.";
            return false;
        }

        if (validateRegisteredOwner && identityRegistry != null && IsOwnerReferenceConsistent(out diagnostic) == false)
        {
            return false;
        }

        HashSet<string> placeIds = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> semanticIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (LocalPlaceRuntime place in places)
        {
            if (place == null
                || string.IsNullOrWhiteSpace(place.RuntimeId) == true
                || place.OwningTopology != this
                || placeIds.Add(place.RuntimeId) == false
                || placesByRuntimeId.TryGetValue(place.RuntimeId, out LocalPlaceRuntime mappedPlace) == false
                || mappedPlace != place)
            {
                diagnostic = "Local topology contains an invalid or duplicate LocalPlace.";
                return false;
            }

            if (owner.SemanticOwner != null
                && (string.IsNullOrWhiteSpace(place.SemanticId)
                    || !semanticIds.Add(place.SemanticId)))
            {
                diagnostic = "Semantic local topology requires unique stable IDs for every LocalPlace.";
                return false;
            }

            if (place.Parent != null && ContainsPlace(place.Parent) == false)
            {
                diagnostic = $"LocalPlace '{place.RuntimeId}' has a foreign parent.";
                return false;
            }

            if (GetDepth(place) < 0)
            {
                diagnostic = $"LocalPlace '{place.RuntimeId}' participates in a hierarchy cycle.";
                return false;
            }
        }

        HashSet<string> connectionIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (LocalTopologyConnectionRuntime connection in connections)
        {
            if (connection == null
                || string.IsNullOrWhiteSpace(connection.RuntimeId) == true
                || connection.OwningTopology != this
                || connectionIds.Add(connection.RuntimeId) == false
                || connectionsByRuntimeId.TryGetValue(connection.RuntimeId, out LocalTopologyConnectionRuntime mappedConnection) == false
                || mappedConnection != connection
                || ContainsPlace(connection.Origin) == false
                || ContainsPlace(connection.Destination) == false
                || LocalTopologyConnectionRuntime.IsValidTraversalCost(connection.TraversalCost) == false)
            {
                diagnostic = "Local topology contains an invalid connection.";
                return false;
            }

            if (owner.SemanticOwner != null
                && (string.IsNullOrWhiteSpace(connection.SemanticId)
                    || !semanticIds.Add(connection.SemanticId)))
            {
                diagnostic = "Semantic local topology requires unique stable IDs for every LocalConnection.";
                return false;
            }
        }

        foreach (LocalPlaceRuntime entryPoint in entryPoints)
        {
            if (ContainsPlace(entryPoint) == false)
            {
                diagnostic = "Local topology contains an entry point that is outside the topology.";
                return false;
            }
        }

        return true;
    }

    private bool WouldCreateCycle(LocalPlaceRuntime place, LocalPlaceRuntime parent)
    {
        HashSet<LocalPlaceRuntime> visited = new HashSet<LocalPlaceRuntime>();
        LocalPlaceRuntime current = parent;
        while (current != null && visited.Add(current) == true)
        {
            if (current == place)
            {
                return true;
            }

            current = current.Parent;
        }

        return false;
    }

    private LocalPlaceRuntime SelectNextUnsettledPlace(
        Dictionary<string, float> distances,
        HashSet<string> settledPlaceRuntimeIds)
    {
        LocalPlaceRuntime selected = null;
        float selectedDistance = float.PositiveInfinity;

        // The places list is insertion ordered, so equal-cost frontier choices are stable.
        foreach (LocalPlaceRuntime place in places)
        {
            if (place == null
                || settledPlaceRuntimeIds.Contains(place.RuntimeId) == true
                || distances.TryGetValue(place.RuntimeId, out float distance) == false
                || distance >= selectedDistance)
            {
                continue;
            }

            selected = place;
            selectedDistance = distance;
        }

        return selected;
    }

    private bool IsOwnerReferenceConsistent(out string diagnostic)
    {
        diagnostic = null;

        if (!identityRegistry.TryGetTopologyOwnerIdentity(owner.OwnerKind, owner.OwnerRuntimeId,
                out LocalTopologyRegisteredOwnerIdentity registeredOwner)
            || registeredOwner == null)
        {
            diagnostic = $"Local topology owner '{owner.OwnerRuntimeId}' is not registered as {owner.OwnerKind}.";
            return false;
        }

        if (registeredOwner.OwnerKind != owner.OwnerKind
            || string.IsNullOrWhiteSpace(registeredOwner.MacroLocationRuntimeId)
            || !string.Equals(registeredOwner.MacroLocationRuntimeId, owner.MacroLocationRuntimeId, StringComparison.Ordinal))
        {
            diagnostic = $"Local topology owner '{owner.OwnerRuntimeId}' does not match its registered macro Location.";
            return false;
        }

        if (owner.SemanticOwner != null
            && (!string.Equals(registeredOwner.SiteInstanceId, owner.SemanticOwner.SiteInstanceId, StringComparison.Ordinal)
                || (!string.IsNullOrEmpty(owner.SemanticOwner.DefinitionId)
                    && !string.Equals(registeredOwner.DefinitionId, owner.SemanticOwner.DefinitionId, StringComparison.Ordinal))))
        {
            diagnostic = "Local topology semantic owner does not match its registered ExplorableSite identity.";
            return false;
        }

        return true;
    }
}
public sealed class LocalTopologyStore : IAuthoritativeMutationGuardBindable
{
    internal sealed class ConnectedWorldSealToken
    {
        internal ConnectedWorldSealToken() { }
    }

    private readonly MutationGuardBinding mutationGuardBinding = new MutationGuardBinding();
    private readonly ILocalTopologyIdentityRegistry identityRegistry;
    private readonly List<LocalTopologyRuntime> topologies = new List<LocalTopologyRuntime>();
    private readonly Dictionary<string, LocalTopologyRuntime> topologiesByOwnerRuntimeId =
        new Dictionary<string, LocalTopologyRuntime>(StringComparer.Ordinal);
    private readonly Dictionary<string, LocalTopologyRuntime> topologiesBySiteInstanceId =
        new Dictionary<string, LocalTopologyRuntime>(StringComparer.Ordinal);
    private readonly HashSet<string> semanticMemberIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly IReadOnlyList<LocalTopologyRuntime> readOnlyTopologies;
    private long mutationEpoch;
    private bool connectedWorldSealed;
    private ExplorableSiteStore connectedWorldSiteStore;
    private SpatialAuthorityStore connectedWorldSpatialAuthority;
    private LegacySpatialAnchorBindingStore connectedWorldAnchorBindings;
    private ConnectedWorldTopologyRuntime connectedWorldSealOwner;
    private ConnectedWorldSealToken connectedWorldSealToken;

    public IReadOnlyList<LocalTopologyRuntime> Topologies => readOnlyTopologies;
    public long MutationEpoch => mutationEpoch;
    public bool IsConnectedWorldSealed => connectedWorldSealed;
    internal bool UsesIdentityRegistry(ILocalTopologyIdentityRegistry candidate) => ReferenceEquals(identityRegistry, candidate);

    public LocalTopologyStore(ILocalTopologyIdentityRegistry identityRegistry)
    {
        this.identityRegistry = identityRegistry ?? throw new ArgumentNullException(nameof(identityRegistry));
        readOnlyTopologies = topologies.AsReadOnly();
    }

    public bool Add(LocalTopologyRuntime topology)
    {
        return TryAddTopology(topology, out _);
    }

    public bool TryAddTopology(LocalTopologyRuntime topology, out string diagnostic)
    {
        return TryAddTopologyCore(topology, null, out diagnostic);
    }

    internal bool TryAddTopologyForP10Genesis(
        LocalTopologyRuntime topology,
        Action<string> completedMutation,
        out string diagnostic)
    {
        return TryAddTopologyCore(topology, completedMutation, out diagnostic);
    }

    private bool TryAddTopologyCore(
        LocalTopologyRuntime topology,
        Action<string> completedMutation,
        out string diagnostic)
    {
        diagnostic = null;

        if (!mutationGuardBinding.CanMutate)
        {
            diagnostic = "The SimulationRuntime is faulted.";
            return false;
        }

        if (connectedWorldSealed)
        {
            diagnostic = "Connected World topology is sealed after genesis.";
            return false;
        }

        if (mutationEpoch == long.MaxValue)
        {
            diagnostic = "Local topology mutation epoch is exhausted.";
            return false;
        }

        if (topology == null)
        {
            diagnostic = "Local topology is null.";
            return false;
        }

        if (topology.IdentityRegistry != identityRegistry)
        {
            diagnostic = "Local topology must use this store's identity registry.";
            return false;
        }

        if (topology.IsPublished == true)
        {
            diagnostic = "Local topology is already published.";
            return false;
        }

        if (topology.TryValidate(out diagnostic) == false)
        {
            return false;
        }

        LocalTopologyOwnerReference owner = topology.Owner;
        if (topologiesByOwnerRuntimeId.ContainsKey(owner.OwnerRuntimeId) == true)
        {
            diagnostic = $"Owner '{owner.OwnerRuntimeId}' already has an active local topology.";
            return false;
        }

        if (owner.SemanticOwner != null
            && topologiesBySiteInstanceId.ContainsKey(owner.SemanticOwner.SiteInstanceId))
        {
            diagnostic = "A semantic SiteInstanceId can own only one LocalTopology.";
            return false;
        }

        HashSet<string> pendingSemanticMemberIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (LocalPlaceRuntime place in topology.Places)
        {
            if (string.IsNullOrWhiteSpace(place?.SemanticId)) continue;
            if (!pendingSemanticMemberIds.Add(place.SemanticId) || semanticMemberIds.Contains(place.SemanticId))
            {
                diagnostic = "Local topology contains a duplicate stable semantic member ID.";
                return false;
            }
        }
        foreach (LocalTopologyConnectionRuntime connection in topology.Connections)
        {
            if (string.IsNullOrWhiteSpace(connection?.SemanticId)) continue;
            if (!pendingSemanticMemberIds.Add(connection.SemanticId) || semanticMemberIds.Contains(connection.SemanticId))
            {
                diagnostic = "Local topology contains a duplicate stable semantic member ID.";
                return false;
            }
        }

        if (IsOwnerReferenceConsistent(owner, out diagnostic) == false)
        {
            return false;
        }

        var orderedSemanticMemberIds = new List<string>(pendingSemanticMemberIds);
        orderedSemanticMemberIds.Sort(StringComparer.Ordinal);
        bool identityMembersRegistered = false;
        bool ownerIndexAdded = false;
        bool semanticOwnerIndexAdded = false;
        int semanticIdsAdded = 0;
        bool topologyListAdded = false;
        bool markedPublished = false;
        bool mutationEpochAdvanced = false;
        try
        {
            bool registeredMembers = completedMutation == null
                ? identityRegistry.TryRegisterLocalTopologyMembers(topology.Places, topology.Connections, out diagnostic)
                : identityRegistry.TryRegisterLocalTopologyMembersForP10Genesis(
                    topology.Places, topology.Connections, completedMutation, out diagnostic);
            if (!registeredMembers) return false;
            identityMembersRegistered = true;
            completedMutation?.Invoke("LocalTopologyStore.IdentityMembers");

            topologiesByOwnerRuntimeId.Add(owner.OwnerRuntimeId, topology);
            ownerIndexAdded = true;
            completedMutation?.Invoke("LocalTopologyStore.OwnerRuntimeIndex");

            if (owner.SemanticOwner != null)
            {
                topologiesBySiteInstanceId.Add(owner.SemanticOwner.SiteInstanceId, topology);
                semanticOwnerIndexAdded = true;
                completedMutation?.Invoke("LocalTopologyStore.SiteInstanceIndex");
            }

            for (int i = 0; i < orderedSemanticMemberIds.Count; i++)
            {
                semanticMemberIds.Add(orderedSemanticMemberIds[i]);
                semanticIdsAdded++;
                completedMutation?.Invoke("LocalTopologyStore.SemanticMember." + i.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            topologies.Add(topology);
            topologyListAdded = true;
            completedMutation?.Invoke("LocalTopologyStore.TopologyList");

            topology.MarkPublished();
            markedPublished = true;
            completedMutation?.Invoke("LocalTopologyStore.PublishedState");
            mutationEpoch++;
            mutationEpochAdvanced = true;
            completedMutation?.Invoke("LocalTopologyStore.MutationEpoch");
            return true;
        }
        catch
        {
            if (mutationEpochAdvanced) mutationEpoch--;
            if (markedPublished) topology.MarkDraftAfterGenesisRollback();
            if (topologyListAdded) topologies.RemoveAt(topologies.Count - 1);
            for (int i = semanticIdsAdded - 1; i >= 0; i--)
                semanticMemberIds.Remove(orderedSemanticMemberIds[i]);
            if (semanticOwnerIndexAdded) topologiesBySiteInstanceId.Remove(owner.SemanticOwner.SiteInstanceId);
            if (ownerIndexAdded) topologiesByOwnerRuntimeId.Remove(owner.OwnerRuntimeId);
            if (identityMembersRegistered)
                identityRegistry.RollbackGenesisLocalTopologyMembers(topology.Places, topology.Connections);
            throw;
        }
    }

    internal void RollbackGenesisTopology(LocalTopologyRuntime topology)
    {
        if (connectedWorldSealed || mutationEpoch <= 0
            || topology == null || !topology.IsPublished
            || !topologiesByOwnerRuntimeId.TryGetValue(topology.Owner.OwnerRuntimeId, out LocalTopologyRuntime current)
            || !ReferenceEquals(topology, current)
            || (topology.Owner.SemanticOwner != null
                && (!topologiesBySiteInstanceId.TryGetValue(topology.Owner.SemanticOwner.SiteInstanceId, out current)
                    || !ReferenceEquals(topology, current)))
            || topologies.Count == 0 || !ReferenceEquals(topologies[topologies.Count - 1], topology))
            throw new InvalidOperationException("Cannot roll back the P10-B LocalTopology publication.");
        topologiesByOwnerRuntimeId.Remove(topology.Owner.OwnerRuntimeId);
        if (topology.Owner.SemanticOwner != null)
            topologiesBySiteInstanceId.Remove(topology.Owner.SemanticOwner.SiteInstanceId);
        foreach (LocalPlaceRuntime place in topology.Places)
            if (!string.IsNullOrWhiteSpace(place.SemanticId)) semanticMemberIds.Remove(place.SemanticId);
        foreach (LocalTopologyConnectionRuntime connection in topology.Connections)
            if (!string.IsNullOrWhiteSpace(connection.SemanticId)) semanticMemberIds.Remove(connection.SemanticId);
        identityRegistry.RollbackGenesisLocalTopologyMembers(topology.Places, topology.Connections);
        topologies.RemoveAt(topologies.Count - 1);
        topology.MarkDraftAfterGenesisRollback();
        mutationEpoch--;
    }

    /// <summary>
    /// Restores the pre-seal state while an unpublished Connected World
    /// genesis transaction is unwinding. This is not a live-session mutation API.
    /// </summary>
    internal void RollbackConnectedWorldSealForGenesisFailure(
        ConnectedWorldTopologyRuntime owner)
    {
        IConnectedWorldGenesisIdentityRegistry connectedIdentityRegistry =
            identityRegistry as IConnectedWorldGenesisIdentityRegistry;
        if (!connectedWorldSealed || mutationEpoch <= 0 || owner == null || owner.IsPublished
            || connectedIdentityRegistry == null || !connectedIdentityRegistry.IsConnectedWorldWritesSealed
            || !ReferenceEquals(owner, connectedWorldSealOwner)
            || !ReferenceEquals(owner.Topologies, this)
            || connectedWorldSiteStore == null || connectedWorldSpatialAuthority == null
            || connectedWorldAnchorBindings == null
            || !ReferenceEquals(owner.Sites, connectedWorldSiteStore)
            || !ReferenceEquals(owner.SpatialAuthority, connectedWorldSpatialAuthority)
            || !ReferenceEquals(owner.AnchorBindings, connectedWorldAnchorBindings)
            || connectedWorldSealToken == null
            || !connectedWorldSiteStore.IsConnectedWorldWritesSealed
            || !connectedWorldSpatialAuthority.IsConnectedWorldWritesSealed
            || !connectedWorldAnchorBindings.IsConnectedWorldWritesSealed)
            throw new InvalidOperationException("There is no complete Connected World genesis seal to roll back.");
        foreach (LocalTopologyRuntime topology in topologies)
        {
            if (topology == null || !topology.IsPublished || !topology.IsMutationSealed)
                throw new InvalidOperationException("Connected World seal rollback found an inconsistent topology state.");
        }
        foreach (LocalTopologyRuntime topology in topologies)
            topology.MarkUnsealedForGenesisRollback();
        connectedIdentityRegistry.RollbackConnectedWorldSealForGenesisFailure(owner, connectedWorldSealToken);
        connectedWorldSiteStore.RollbackConnectedWorldSealForGenesisFailure(owner, connectedWorldSealToken);
        connectedWorldAnchorBindings.RollbackConnectedWorldSealForGenesisFailure(owner, connectedWorldSealToken);
        connectedWorldSpatialAuthority.RollbackConnectedWorldSealForGenesisFailure(owner, connectedWorldSealToken);
        connectedWorldSiteStore = null;
        connectedWorldAnchorBindings = null;
        connectedWorldSpatialAuthority = null;
        connectedWorldSealOwner = null;
        connectedWorldSealToken = null;
        connectedWorldSealed = false;
        mutationEpoch--;
    }

    /// <summary>
    /// Permanently seals this runtime's topology after Connected World genesis. Legacy
    /// Daily-v1 does not call this method and retains its existing mutation behavior.
    /// </summary>
    internal bool TrySealConnectedWorld(
        ConnectedWorldTopologyGenesisBindings bindings,
        ExplorableSiteStore siteStore,
        SpatialAuthorityStore spatialAuthority,
        LegacySpatialAnchorBindingStore anchorBindings,
        ConnectedWorldTopologyRuntime sealOwner,
        out string diagnostic)
    {
        diagnostic = null;
        if (!mutationGuardBinding.CanMutate)
        {
            diagnostic = "The SimulationRuntime is faulted.";
            return false;
        }
        if (connectedWorldSealed)
        {
            diagnostic = "Connected World topology is already sealed.";
            return false;
        }
        if (mutationEpoch == long.MaxValue)
        {
            diagnostic = "Local topology mutation epoch is exhausted.";
            return false;
        }
        if (sealOwner == null || sealOwner.IsPublished
            || !ReferenceEquals(sealOwner.Topologies, this)
            || !ReferenceEquals(sealOwner.Bindings, bindings)
            || !ReferenceEquals(sealOwner.Sites, siteStore)
            || !ReferenceEquals(sealOwner.SpatialAuthority, spatialAuthority)
            || !ReferenceEquals(sealOwner.AnchorBindings, anchorBindings)
            || bindings == null
            || !bindings.TryValidate(identityRegistry, this, siteStore, spatialAuthority,
                anchorBindings, out diagnostic))
        {
            diagnostic = diagnostic ?? "Connected World genesis binding validation failed.";
            return false;
        }
        foreach (LocalTopologyRuntime topology in topologies)
        {
            if (topology == null || !topology.IsPublished
                || !ReferenceEquals(topology.IdentityRegistry, identityRegistry)
                || !topology.TryValidate(out diagnostic)
                || !IsOwnerReferenceConsistent(topology.Owner, out diagnostic))
            {
                diagnostic = diagnostic ?? "Connected World topology cannot be sealed with an invalid owner or graph.";
                return false;
            }
        }
        var sealToken = new ConnectedWorldSealToken();
        if (!spatialAuthority.TrySealConnectedWorldWrites(sealOwner, sealToken, out diagnostic))
            return false;
        if (!anchorBindings.TrySealConnectedWorldWrites(sealOwner, sealToken, out diagnostic))
        {
            spatialAuthority.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            return false;
        }
        if (!siteStore.TrySealConnectedWorldWrites(sealOwner, sealToken, out diagnostic))
        {
            anchorBindings.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            spatialAuthority.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            return false;
        }

        IConnectedWorldGenesisIdentityRegistry connectedIdentityRegistry =
            identityRegistry as IConnectedWorldGenesisIdentityRegistry;
        if (connectedIdentityRegistry == null
            || !connectedIdentityRegistry.TrySealConnectedWorldWrites(sealOwner, sealToken, out diagnostic))
        {
            siteStore.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            anchorBindings.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            spatialAuthority.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            return false;
        }

        int sealedTopologyCount = 0;
        try
        {
            foreach (LocalTopologyRuntime topology in topologies)
            {
                topology.MarkMutationSealed();
                sealedTopologyCount++;
            }
            connectedWorldSiteStore = siteStore;
            connectedWorldSpatialAuthority = spatialAuthority;
            connectedWorldAnchorBindings = anchorBindings;
            connectedWorldSealOwner = sealOwner;
            connectedWorldSealToken = sealToken;
            connectedWorldSealed = true;
            mutationEpoch++;
            return true;
        }
        catch
        {
            for (int i = sealedTopologyCount - 1; i >= 0; i--)
                if (topologies[i].IsMutationSealed)
                    topologies[i].MarkUnsealedForGenesisRollback();
            connectedWorldSealed = false;
            connectedWorldSiteStore = null;
            connectedWorldSpatialAuthority = null;
            connectedWorldAnchorBindings = null;
            connectedWorldSealOwner = null;
            connectedWorldSealToken = null;
            connectedIdentityRegistry.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            siteStore.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            anchorBindings.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            spatialAuthority.RollbackConnectedWorldSealForGenesisFailure(sealOwner, sealToken);
            throw;
        }
    }

    internal bool TryCaptureConnectedWorldOwnerCut(
        ConnectedWorldTopologyGenesisBindings bindings,
        ExplorableSiteStore siteStore,
        SpatialAuthorityStore spatialAuthority,
        LegacySpatialAnchorBindingStore anchorBindings,
        ILocalTopologyCompletedCutIdentity completedCut,
        out LocalTopologyOwnerCutWitness witness,
        out string diagnostic)
    {
        witness = null;
        diagnostic = null;
        if (!connectedWorldSealed || siteStore == null || spatialAuthority == null || anchorBindings == null
            || !ReferenceEquals(siteStore, connectedWorldSiteStore)
            || !ReferenceEquals(spatialAuthority, connectedWorldSpatialAuthority)
            || !ReferenceEquals(anchorBindings, connectedWorldAnchorBindings)
            || connectedWorldSealOwner == null
            || connectedWorldSealToken == null
            || !ReferenceEquals(connectedWorldSealOwner.Sites, siteStore)
            || !siteStore.IsConnectedWorldWritesSealed
            || !spatialAuthority.IsConnectedWorldWritesSealed
            || !anchorBindings.IsConnectedWorldWritesSealed
            || completedCut == null || !completedCut.IsCompleted
            || completedCut.CompletedBoundary <= 0 || completedCut.OwnerIdentity == null)
        {
            diagnostic = "A sealed topology and a live completed-boundary owner are required.";
            return false;
        }
        if (bindings == null
            || !bindings.TryValidate(identityRegistry, this, siteStore, spatialAuthority,
                anchorBindings, out diagnostic))
        {
            diagnostic = diagnostic ?? "Connected World completed-cut binding validation failed.";
            return false;
        }
        if (!TryGetTopologyForOwner(bindings.SiteRuntimeId, out LocalTopologyRuntime topology)
            || !topology.IsMutationSealed || topology.Owner.SemanticOwner == null
            || !LocalTopologyStampEncoder.TryEncode(
                topology, bindings.SiteInstanceId, bindings.SiteDefinitionId,
                bindings.SiteLocationId.Value, out LocalTopologyStamp beforeStamp, out diagnostic))
        {
            diagnostic = diagnostic ?? "The sealed authored Ruin graph could not be stamped.";
            return false;
        }

        object censusOwner = identityRegistry.CensusOwnerIdentity;
        object boundaryOwner = completedCut.OwnerIdentity;
        long censusRevision = identityRegistry.CensusRevision;
        long coreIdentityIndexRevision = identityRegistry.CoreIdentityIndexRevision;
        long anchorRevision = anchorBindings?.Revision ?? -1L;
        long siteRevision = siteStore.Revision;
        long authorityRevision = spatialAuthority.Revision;
        long topologyRevision = topology.Revision;
        long topologyEpoch = mutationEpoch;
        long completedBoundary = completedCut.CompletedBoundary;
        if (censusOwner == null || !completedCut.IsCompleted
            || !ReferenceEquals(boundaryOwner, completedCut.OwnerIdentity)
            || completedBoundary != completedCut.CompletedBoundary
            || !bindings.TryValidate(identityRegistry, this, siteStore, spatialAuthority,
                anchorBindings, out diagnostic)
            || !LocalTopologyStampEncoder.TryEncode(
                topology, bindings.SiteInstanceId, bindings.SiteDefinitionId,
                bindings.SiteLocationId.Value, out LocalTopologyStamp afterStamp, out diagnostic)
            || !connectedWorldSealed || mutationEpoch != topologyEpoch
            || !topology.IsMutationSealed || topology.Revision != topologyRevision
            || !ReferenceEquals(censusOwner, identityRegistry.CensusOwnerIdentity)
            || censusRevision != identityRegistry.CensusRevision
            || coreIdentityIndexRevision != identityRegistry.CoreIdentityIndexRevision
            || anchorRevision != anchorBindings?.Revision
            || siteRevision != siteStore.Revision
            || authorityRevision != spatialAuthority.Revision
            || !completedCut.IsCompleted || completedBoundary != completedCut.CompletedBoundary
            || !ReferenceEquals(boundaryOwner, completedCut.OwnerIdentity)
            || !BytesEqual(beforeStamp.CanonicalBytes, afterStamp.CanonicalBytes))
        {
            diagnostic = diagnostic ?? "Connected World owner, graph, census, seal, or completed boundary changed during capture.";
            return false;
        }

        witness = new LocalTopologyOwnerCutWitness(
            bindings, completedBoundary, topologyRevision, censusRevision,
            coreIdentityIndexRevision, anchorRevision, siteRevision,
            authorityRevision, topologyEpoch, censusOwner, boundaryOwner, afterStamp.Digest);
        return true;
    }

    public bool TryAddPlace(
        LocalTopologyRuntime topology,
        LocalPlaceRuntime place,
        out string diagnostic)
    {
        return TryAddPlace(topology, place, null, false, out diagnostic);
    }

    public bool TryAddPlace(
        LocalTopologyRuntime topology,
        LocalPlaceRuntime place,
        bool isEntryPoint,
        out string diagnostic)
    {
        return TryAddPlace(topology, place, null, isEntryPoint, out diagnostic);
    }

    public bool TryAddPlace(
        LocalTopologyRuntime topology,
        LocalPlaceRuntime place,
        LocalPlaceRuntime parent,
        out string diagnostic)
    {
        return TryAddPlace(topology, place, parent, false, out diagnostic);
    }

    public bool TryAddPlace(
        LocalTopologyRuntime topology,
        LocalPlaceRuntime place,
        LocalPlaceRuntime parent,
        bool isEntryPoint,
        out string diagnostic)
    {
        diagnostic = null;

        if (!mutationGuardBinding.CanMutate)
        {
            diagnostic = "The SimulationRuntime is faulted.";
            return false;
        }

        if (connectedWorldSealed || mutationEpoch == long.MaxValue)
        {
            diagnostic = connectedWorldSealed
                ? "Connected World topology is sealed after genesis."
                : "Local topology mutation epoch is exhausted.";
            return false;
        }

        if (TryPreparePublishedTopology(topology, out diagnostic) == false)
        {
            return false;
        }

        if (topology.CanAddPlace(place, parent, out diagnostic) == false)
        {
            return false;
        }

        if (!topology.CanAdvanceRevision)
        {
            diagnostic = "Local topology revision is exhausted.";
            return false;
        }

        if (!CanAddSemanticMember(topology, place?.SemanticId, out diagnostic))
        {
            return false;
        }

        if (identityRegistry.IsRuntimeIdAvailable(place.RuntimeId) == false)
        {
            diagnostic = $"LocalPlace RuntimeId '{place.RuntimeId}' is already registered.";
            return false;
        }

        if (identityRegistry.RegisterLocalPlace(place) == false)
        {
            diagnostic = $"Could not publish LocalPlace RuntimeId '{place.RuntimeId}'.";
            return false;
        }

        topology.AddPlaceFromValidatedMutation(place, parent, isEntryPoint);
        if (!string.IsNullOrWhiteSpace(place.SemanticId)) semanticMemberIds.Add(place.SemanticId);
        mutationEpoch++;
        return true;
    }

    public bool TryAddConnection(
        LocalTopologyRuntime topology,
        LocalTopologyConnectionRuntime connection,
        out string diagnostic)
    {
        diagnostic = null;

        if (!mutationGuardBinding.CanMutate)
        {
            diagnostic = "The SimulationRuntime is faulted.";
            return false;
        }

        if (connectedWorldSealed || mutationEpoch == long.MaxValue)
        {
            diagnostic = connectedWorldSealed
                ? "Connected World topology is sealed after genesis."
                : "Local topology mutation epoch is exhausted.";
            return false;
        }

        if (TryPreparePublishedTopology(topology, out diagnostic) == false)
        {
            return false;
        }

        if (topology.CanAddConnection(connection, out diagnostic) == false)
        {
            return false;
        }

        if (!topology.CanAdvanceRevision)
        {
            diagnostic = "Local topology revision is exhausted.";
            return false;
        }

        if (!CanAddSemanticMember(topology, connection?.SemanticId, out diagnostic))
        {
            return false;
        }

        if (identityRegistry.IsRuntimeIdAvailable(connection.RuntimeId) == false)
        {
            diagnostic = $"LocalConnection RuntimeId '{connection.RuntimeId}' is already registered.";
            return false;
        }

        if (identityRegistry.RegisterLocalConnection(connection) == false)
        {
            diagnostic = $"Could not publish LocalConnection RuntimeId '{connection.RuntimeId}'.";
            return false;
        }

        topology.AddConnectionFromValidatedMutation(connection);
        if (!string.IsNullOrWhiteSpace(connection.SemanticId)) semanticMemberIds.Add(connection.SemanticId);
        mutationEpoch++;
        return true;
    }

    private bool CanAddSemanticMember(LocalTopologyRuntime topology, string semanticId, out string diagnostic)
    {
        diagnostic = null;
        if (topology.Owner.SemanticOwner != null && string.IsNullOrWhiteSpace(semanticId))
        {
            diagnostic = "Semantic local topology requires a stable ID for every published member.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(semanticId)) return true;
        if (semanticMemberIds.Contains(semanticId))
        {
            diagnostic = "Local topology contains a duplicate stable semantic member ID.";
            return false;
        }
        return true;
    }

    public bool HasTopologyForOwner(string ownerRuntimeId)
    {
        return string.IsNullOrWhiteSpace(ownerRuntimeId) == false
            && topologiesByOwnerRuntimeId.ContainsKey(ownerRuntimeId);
    }

    public bool TryGetTopologyForOwner(string ownerRuntimeId, out LocalTopologyRuntime topology)
    {
        if (string.IsNullOrWhiteSpace(ownerRuntimeId) == false
            && topologiesByOwnerRuntimeId.TryGetValue(ownerRuntimeId, out topology) == true)
        {
            return true;
        }

        topology = null;
        return false;
    }

    internal bool TryValidateConnectedWorldMembership(
        string cityRuntimeId,
        string siteRuntimeId,
        out string diagnostic)
    {
        diagnostic = null;
        if (string.IsNullOrWhiteSpace(cityRuntimeId) || string.IsNullOrWhiteSpace(siteRuntimeId)
            || string.Equals(cityRuntimeId, siteRuntimeId, StringComparison.Ordinal)
            || topologies.Count != 2
            || !topologiesByOwnerRuntimeId.TryGetValue(cityRuntimeId, out LocalTopologyRuntime cityTopology)
            || !topologiesByOwnerRuntimeId.TryGetValue(siteRuntimeId, out LocalTopologyRuntime siteTopology)
            || cityTopology == null || siteTopology == null
            || cityTopology.Owner.OwnerKind != LocalTopologyOwnerKind.City
            || siteTopology.Owner.OwnerKind != LocalTopologyOwnerKind.ExplorableSite
            || !ReferenceEquals(cityTopology.IdentityRegistry, identityRegistry)
            || !ReferenceEquals(siteTopology.IdentityRegistry, identityRegistry))
        {
            diagnostic = "Connected World requires the exact published City and Ruin topologies in one store.";
            return false;
        }

        HashSet<LocalTopologyRuntime> exactTopologies = new HashSet<LocalTopologyRuntime>
        {
            cityTopology,
            siteTopology
        };
        if (exactTopologies.Count != 2)
        {
            diagnostic = "Connected World topology owners are aliased.";
            return false;
        }

        foreach (LocalTopologyRuntime topology in topologies)
        {
            if (!exactTopologies.Contains(topology) || !topology.IsPublished
                || !topologiesByOwnerRuntimeId.TryGetValue(topology.Owner.OwnerRuntimeId, out LocalTopologyRuntime indexedTopology)
                || !ReferenceEquals(indexedTopology, topology)
                || !identityRegistry.TryGetTopologyOwnerIdentity(
                    topology.Owner.OwnerKind, topology.Owner.OwnerRuntimeId,
                    out LocalTopologyRegisteredOwnerIdentity ownerIdentity)
                || ownerIdentity == null
                || ownerIdentity.OwnerKind != topology.Owner.OwnerKind
                || !string.Equals(ownerIdentity.RuntimeId, topology.Owner.OwnerRuntimeId, StringComparison.Ordinal)
                || !string.Equals(ownerIdentity.MacroLocationRuntimeId,
                    topology.Owner.MacroLocationRuntimeId, StringComparison.Ordinal)
                || !topology.TryValidate(out diagnostic))
            {
                diagnostic = diagnostic ?? "Connected World topology owner or published graph does not match its registered Core owner.";
                return false;
            }

            if (topology.Owner.SemanticOwner != null
                && (!string.Equals(ownerIdentity.SiteInstanceId,
                        topology.Owner.SemanticOwner.SiteInstanceId, StringComparison.Ordinal)
                    || !string.Equals(ownerIdentity.DefinitionId,
                        topology.Owner.SemanticOwner.DefinitionId, StringComparison.Ordinal)
                    || !topologiesBySiteInstanceId.TryGetValue(
                        topology.Owner.SemanticOwner.SiteInstanceId, out LocalTopologyRuntime indexedSiteTopology)
                    || !ReferenceEquals(indexedSiteTopology, topology)))
            {
                diagnostic = "Connected World Ruin identity is not indexed to the exact published topology.";
                return false;
            }

            foreach (LocalPlaceRuntime place in topology.Places)
                if (place == null || !ReferenceEquals(place.OwningTopology, topology)
                    || !identityRegistry.TryGetLocalPlace(place.RuntimeId, out LocalPlaceRuntime registeredPlace)
                    || !ReferenceEquals(registeredPlace, place))
                {
                    diagnostic = "Connected World LocalPlace membership differs from the exact registered Core identity.";
                    return false;
                }

            foreach (LocalTopologyConnectionRuntime connection in topology.Connections)
                if (connection == null
                    || !identityRegistry.TryGetLocalConnection(connection.RuntimeId,
                        out LocalTopologyConnectionRuntime registeredConnection)
                    || !ReferenceEquals(registeredConnection, connection)
                    || !ReferenceEquals(connection.Origin?.OwningTopology, topology)
                    || !ReferenceEquals(connection.Destination?.OwningTopology, topology))
                {
                    diagnostic = "Connected World LocalConnection membership differs from the exact registered Core identity.";
                    return false;
                }
        }

        return true;
    }

    public bool TryGetTopologyForSemanticOwner(
        LocalTopologySemanticOwnerReference semanticOwner,
        out LocalTopologyRuntime topology)
    {
        if (semanticOwner != null
            && topologiesBySiteInstanceId.TryGetValue(semanticOwner.SiteInstanceId, out topology)
            && semanticOwner.Equals(topology.Owner.SemanticOwner))
            return true;
        topology = null;
        return false;
    }

    public bool TryResolveSemanticOwnerRuntimeId(
        LocalTopologySemanticOwnerReference semanticOwner,
        out string ownerRuntimeId)
    {
        ownerRuntimeId = null;
        if (!TryResolveSemanticOwner(semanticOwner, out ExplorableSiteRuntime site)) return false;
        ownerRuntimeId = site.RuntimeId;
        return true;
    }

    public bool TryResolveSemanticOwner(
        LocalTopologySemanticOwnerReference semanticOwner,
        out ExplorableSiteRuntime site)
    {
        site = null;
        if (!TryGetTopologyForSemanticOwner(semanticOwner, out LocalTopologyRuntime topology)) return false;
        if (!identityRegistry.TryGetExplorableSiteWithoutLogging(topology.Owner.OwnerRuntimeId, out site)
            || !string.Equals(site.SiteInstanceId, semanticOwner.SiteInstanceId, StringComparison.Ordinal)
            || (!string.IsNullOrEmpty(semanticOwner.DefinitionId)
                && !string.Equals(site.DefinitionId, semanticOwner.DefinitionId, StringComparison.Ordinal)))
        {
            site = null;
            return false;
        }
        return true;
    }

    public bool TryGetLocalPlace(string runtimeId, out LocalPlaceRuntime place)
    {
        return identityRegistry.TryGetLocalPlace(runtimeId, out place);
    }

    public bool TryGetLocalConnection(string runtimeId, out LocalTopologyConnectionRuntime connection)
    {
        return identityRegistry.TryGetLocalConnection(runtimeId, out connection);
    }

    private bool TryPreparePublishedTopology(
        LocalTopologyRuntime topology,
        out string diagnostic)
    {
        diagnostic = null;

        if (topology == null)
        {
            diagnostic = "Local topology is null.";
            return false;
        }

        if (!ReferenceEquals(topology.IdentityRegistry, identityRegistry))
        {
            diagnostic = "Local topology must use this store's RuntimeIdentityRegistry.";
            return false;
        }

        if (topology.IsPublished == false)
        {
            diagnostic = "Local topology must be published before it can be expanded through the store.";
            return false;
        }

        if (topologiesByOwnerRuntimeId.TryGetValue(topology.Owner.OwnerRuntimeId, out LocalTopologyRuntime storedTopology) == false
            || storedTopology != topology)
        {
            diagnostic = "Local topology is not published by this store.";
            return false;
        }

        if (topology.TryValidate(out diagnostic) == false)
        {
            return false;
        }

        if (IsOwnerReferenceConsistent(topology.Owner, out diagnostic) == false)
        {
            return false;
        }

        return true;
    }

    internal bool CanBindMutationGuard(AuthoritativeMutationGuard guard) => mutationGuardBinding.CanBindTo(guard);
    internal bool TryBindMutationGuard(AuthoritativeMutationGuard guard) => mutationGuardBinding.TryBindTo(guard);
    bool IAuthoritativeMutationGuardBindable.CanBindMutationGuard(AuthoritativeMutationGuard guard) => CanBindMutationGuard(guard);
    bool IAuthoritativeMutationGuardBindable.TryBindMutationGuard(AuthoritativeMutationGuard guard) => TryBindMutationGuard(guard);

    private bool IsOwnerReferenceConsistent(
        LocalTopologyOwnerReference owner,
        out string diagnostic)
    {
        diagnostic = null;

        if (!identityRegistry.TryGetTopologyOwnerIdentity(owner.OwnerKind, owner.OwnerRuntimeId,
                out LocalTopologyRegisteredOwnerIdentity registeredOwner)
            || registeredOwner == null)
        {
            diagnostic = $"Local topology owner '{owner.OwnerRuntimeId}' is not registered as {owner.OwnerKind}.";
            return false;
        }

        if (registeredOwner.OwnerKind != owner.OwnerKind
            || string.IsNullOrWhiteSpace(registeredOwner.MacroLocationRuntimeId)
            || !string.Equals(registeredOwner.MacroLocationRuntimeId, owner.MacroLocationRuntimeId, StringComparison.Ordinal))
        {
            diagnostic = $"Local topology owner '{owner.OwnerRuntimeId}' does not match its registered macro Location.";
            return false;
        }

        if (owner.SemanticOwner != null
            && (!string.Equals(registeredOwner.SiteInstanceId, owner.SemanticOwner.SiteInstanceId, StringComparison.Ordinal)
                || (!string.IsNullOrEmpty(owner.SemanticOwner.DefinitionId)
                    && !string.Equals(registeredOwner.DefinitionId, owner.SemanticOwner.DefinitionId, StringComparison.Ordinal))))
        {
            diagnostic = "Local topology semantic owner does not match its registered ExplorableSite identity.";
            return false;
        }

        return true;
    }

    private static bool BytesEqual(byte[] left, byte[] right)
    {
        if (ReferenceEquals(left, right)) return true;
        if (left == null || right == null || left.Length != right.Length) return false;
        for (int i = 0; i < left.Length; i++)
            if (left[i] != right[i]) return false;
        return true;
    }
}
