using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>
/// Read-only P8 location identity consumed by anchor ownership. Unity spatial
/// authorities and the detached Core spatial authority implement this same
/// contract; anchor registration never creates or substitutes Location truth.
/// </summary>
public interface ISpatialLocationLookup
{
    bool TryGet(LocationId id, out LocationRecord location);
}

public enum SpatialAnchorOwnerKind { City = 0, ExplorableSite = 1 }

/// <summary>Stable semantic identity of a legacy domain object receiving a spatial anchor.</summary>
public sealed class SpatialAnchorOwnerId : IEquatable<SpatialAnchorOwnerId>, IComparable<SpatialAnchorOwnerId>
{
    public SpatialAnchorOwnerKind Kind { get; }
    public string Value { get; }
    public SpatialAnchorOwnerId(SpatialAnchorOwnerKind kind, string value)
    {
        if (!Enum.IsDefined(typeof(SpatialAnchorOwnerKind), kind)) throw new ArgumentOutOfRangeException(nameof(kind));
        if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("A spatial anchor owner requires a stable domain identity.", nameof(value));
        Kind = kind; Value = value;
    }
    public string StableKey => ((int)Kind).ToString(System.Globalization.CultureInfo.InvariantCulture) + ":" + Value;
    public bool Equals(SpatialAnchorOwnerId other) => other != null && Kind == other.Kind && string.Equals(Value, other.Value, StringComparison.Ordinal);
    public override bool Equals(object obj) => Equals(obj as SpatialAnchorOwnerId);
    public override int GetHashCode() => ((int)Kind * 397) ^ StringComparer.Ordinal.GetHashCode(Value);
    public int CompareTo(SpatialAnchorOwnerId other) => other == null ? 1 : StringComparer.Ordinal.Compare(StableKey, other.StableKey);
}

public sealed class SpatialAnchorBinding
{
    public SpatialAnchorOwnerId OwnerId { get; }
    public LocationId LocationId { get; }
    public string StableKey => OwnerId.StableKey;
    internal SpatialAnchorBinding(SpatialAnchorOwnerId owner, LocationId location) { OwnerId = owner; LocationId = location; }
}

public enum SpatialAnchorBindingFailureCode { None = 0, RuntimeFaulted = 1, InvalidBinding = 2, OwnerAlreadyBound = 3, LocationAlreadyBound = 4, LocationNotRegistered = 5, RevisionOverflow = 6, OwnerNotRegistered = 7, ConnectedWorldSealed = 8 }

public sealed class SpatialAnchorBindingFailure
{
    private SpatialAnchorBindingFailure(SpatialAnchorBindingFailureCode code, string message) { Code = code; Message = message ?? string.Empty; }
    public static SpatialAnchorBindingFailure None { get; } = new SpatialAnchorBindingFailure(SpatialAnchorBindingFailureCode.None, string.Empty);
    public SpatialAnchorBindingFailureCode Code { get; }
    public string Message { get; }
    public bool IsFailure => Code != SpatialAnchorBindingFailureCode.None;
    internal static SpatialAnchorBindingFailure Create(SpatialAnchorBindingFailureCode code, string message) => new SpatialAnchorBindingFailure(code, message);
    public override string ToString() => Code + (Message.Length == 0 ? string.Empty : ": " + Message);
}

/// <summary>
/// Explicit one-to-one bridge from stable City/Site identity to the neutral P8-A Location anchor.
/// It creates no access, containment, or traversal relationship.
/// </summary>
public sealed class LegacySpatialAnchorBindingStore : IAuthoritativeMutationGuardBindable
{
    private readonly MutationGuardBinding mutationGuardBinding = new MutationGuardBinding();
    private readonly ISpatialLocationLookup spatialAuthorityStore;
    private readonly Func<SpatialAnchorOwnerId, bool> ownerExists;
    private readonly Dictionary<string, SpatialAnchorBinding> byOwner = new Dictionary<string, SpatialAnchorBinding>(StringComparer.Ordinal);
    private readonly Dictionary<string, string> ownerByLocation = new Dictionary<string, string>(StringComparer.Ordinal);
    private long revision;
    private bool connectedWorldWritesSealed;
    private ConnectedWorldTopologyRuntime connectedWorldSealOwner;
    private LocalTopologyStore.ConnectedWorldSealToken connectedWorldSealToken;

    public LegacySpatialAnchorBindingStore(ISpatialLocationLookup spatialAuthorityStore)
        : this(spatialAuthorityStore, null)
    {
    }

    internal LegacySpatialAnchorBindingStore(
        ISpatialLocationLookup spatialAuthorityStore,
        Func<SpatialAnchorOwnerId, bool> ownerExists)
    {
        this.spatialAuthorityStore = spatialAuthorityStore ?? throw new ArgumentNullException(nameof(spatialAuthorityStore));
        this.ownerExists = ownerExists;
    }
    public long Revision => revision;
    public int Count => byOwner.Count;
    internal ISpatialLocationLookup SpatialLocationLookup => spatialAuthorityStore;
    internal bool IsConnectedWorldWritesSealed => connectedWorldWritesSealed;
    internal bool IsExactConnectedWorldCensusWitness(int cardinality, long observedRevision)
    {
        ConnectedWorldTopologyRuntime owner = connectedWorldSealOwner;
        return connectedWorldWritesSealed
            && owner != null && connectedWorldSealToken != null
            && ReferenceEquals(owner.AnchorBindings, this)
            && ReferenceEquals(owner.Topologies, connectedWorldSealOwner.Topologies)
            && owner.Topologies.IsConnectedWorldSealed
            && cardinality == 2 && byOwner.Count == 2
            && observedRevision == revision
            && owner.TryValidateOwnerBindings(owner.Bindings, out _);
    }

    internal bool TrySealConnectedWorldWrites(
        ConnectedWorldTopologyRuntime owner,
        LocalTopologyStore.ConnectedWorldSealToken sealToken,
        out string diagnostic)
    {
        diagnostic = null;
        if (!mutationGuardBinding.CanMutate || owner == null || sealToken == null || owner.IsPublished
            || !ReferenceEquals(owner.AnchorBindings, this))
        {
            diagnostic = "The SimulationRuntime is faulted.";
            return false;
        }
        if (connectedWorldWritesSealed)
        {
            diagnostic = "Connected World typed anchor writes are already sealed.";
            return false;
        }
        connectedWorldSealOwner = owner;
        connectedWorldSealToken = sealToken;
        connectedWorldWritesSealed = true;
        return true;
    }

    internal void RollbackConnectedWorldSealForGenesisFailure(
        ConnectedWorldTopologyRuntime owner,
        LocalTopologyStore.ConnectedWorldSealToken sealToken)
    {
        if (!connectedWorldWritesSealed || owner == null || sealToken == null || owner.IsPublished
            || !ReferenceEquals(owner, connectedWorldSealOwner)
            || !ReferenceEquals(sealToken, connectedWorldSealToken)
            || !ReferenceEquals(owner.AnchorBindings, this))
            throw new InvalidOperationException("There is no Connected World typed anchor seal to roll back.");
        connectedWorldWritesSealed = false;
        connectedWorldSealOwner = null;
        connectedWorldSealToken = null;
    }
    public IReadOnlyList<SpatialAnchorBinding> Bindings
    {
        get { List<SpatialAnchorBinding> result = new List<SpatialAnchorBinding>(byOwner.Values); result.Sort((a, b) => a.OwnerId.CompareTo(b.OwnerId)); return new ReadOnlyCollection<SpatialAnchorBinding>(result); }
    }
    public bool TryGet(SpatialAnchorOwnerId owner, out LocationId locationId)
    { locationId = null; if (owner == null || !byOwner.TryGetValue(owner.StableKey, out SpatialAnchorBinding binding)) return false; locationId = binding.LocationId; return true; }

    public bool TryBindCity(string stableCityId, LocationId locationId, out SpatialAnchorBindingFailure failure) =>
        TryBind(new SpatialAnchorOwnerId(SpatialAnchorOwnerKind.City, stableCityId), locationId, out failure);
    public bool TryBindSite(string stableSiteId, LocationId locationId, out SpatialAnchorBindingFailure failure) =>
        TryBind(new SpatialAnchorOwnerId(SpatialAnchorOwnerKind.ExplorableSite, stableSiteId), locationId, out failure);

    public bool TryBind(SpatialAnchorOwnerId owner, LocationId locationId, out SpatialAnchorBindingFailure failure)
    {
        return TryBindCore(owner, locationId, null, out failure);
    }

    internal bool TryBindSiteForP10Genesis(
        string stableSiteId,
        LocationId locationId,
        Action<string> completedMutation,
        out SpatialAnchorBindingFailure failure)
    {
        if (string.IsNullOrWhiteSpace(stableSiteId))
            return Fail(SpatialAnchorBindingFailureCode.InvalidBinding, "Stable domain owner and LocationId are required.", out failure);
        return TryBindCore(new SpatialAnchorOwnerId(SpatialAnchorOwnerKind.ExplorableSite, stableSiteId),
            locationId, completedMutation, out failure);
    }

    internal bool TryBindConnectedWorldSiteForGenesis(
        ExplorableSiteStore profileSiteStore,
        ExplorableSiteRuntime expectedSite,
        LocationId locationId,
        out SpatialAnchorBindingFailure failure)
    {
        if (profileSiteStore == null || expectedSite == null
            || string.IsNullOrWhiteSpace(expectedSite.RuntimeId)
            || !ReferenceEquals(profileSiteStore.GetByRuntimeId(expectedSite.RuntimeId), expectedSite))
            return Fail(SpatialAnchorBindingFailureCode.OwnerNotRegistered,
                "Connected World site anchor requires the exact registered profile-local site owner.", out failure);

        SpatialAnchorOwnerId owner = new SpatialAnchorOwnerId(
            SpatialAnchorOwnerKind.ExplorableSite, expectedSite.RuntimeId);
        return TryBindCore(owner, locationId, null, out failure,
            candidate => candidate != null
                && candidate.Kind == SpatialAnchorOwnerKind.ExplorableSite
                && string.Equals(candidate.Value, expectedSite.RuntimeId, StringComparison.Ordinal)
                && ReferenceEquals(profileSiteStore.GetByRuntimeId(candidate.Value), expectedSite));
    }

    private bool TryBindCore(
        SpatialAnchorOwnerId owner,
        LocationId locationId,
        Action<string> completedMutation,
        out SpatialAnchorBindingFailure failure,
        Func<SpatialAnchorOwnerId, bool> profileGenesisOwnerExists = null)
    {
        if (!mutationGuardBinding.CanMutate) return Fail(SpatialAnchorBindingFailureCode.RuntimeFaulted, "The SimulationRuntime is faulted.", out failure);
        if (connectedWorldWritesSealed) return Fail(SpatialAnchorBindingFailureCode.ConnectedWorldSealed,
            "Connected World typed City/Site anchor writes are sealed after genesis.", out failure);
        if (owner == null || locationId == null) return Fail(SpatialAnchorBindingFailureCode.InvalidBinding, "Stable domain owner and LocationId are required.", out failure);
        if (ownerExists != null && !ownerExists(owner)
            && (profileGenesisOwnerExists == null || !profileGenesisOwnerExists(owner)))
            return Fail(SpatialAnchorBindingFailureCode.OwnerNotRegistered, "City/Site owner must exist in the composed SimulationRuntime or exact private genesis profile.", out failure);
        if (!spatialAuthorityStore.TryGet(locationId, out _)) return Fail(SpatialAnchorBindingFailureCode.LocationNotRegistered, "LocationId must resolve in the supplied SpatialAuthorityStore.", out failure);
        if (byOwner.TryGetValue(owner.StableKey, out SpatialAnchorBinding current))
            return current.LocationId == locationId ? Succeed(out failure) : Fail(SpatialAnchorBindingFailureCode.OwnerAlreadyBound, "A City/Site owner can have exactly one stable Location anchor.", out failure);
        if (ownerByLocation.ContainsKey(locationId.Value)) return Fail(SpatialAnchorBindingFailureCode.LocationAlreadyBound, "Each Location anchor can map to only one City/Site owner.", out failure);
        if (revision == long.MaxValue) return Fail(SpatialAnchorBindingFailureCode.RevisionOverflow, "Spatial anchor binding revision cannot advance.", out failure);
        SpatialAnchorBinding binding = new SpatialAnchorBinding(new SpatialAnchorOwnerId(owner.Kind, owner.Value), new LocationId(locationId.Value));
        bool ownerAdded = false;
        bool locationAdded = false;
        bool revisionAdvanced = false;
        try
        {
            byOwner.Add(owner.StableKey, binding);
            ownerAdded = true;
            completedMutation?.Invoke("LegacySpatialAnchorBindingStore.OwnerIndex");

            ownerByLocation.Add(locationId.Value, owner.StableKey);
            locationAdded = true;
            completedMutation?.Invoke("LegacySpatialAnchorBindingStore.LocationIndex");

            revision++;
            revisionAdvanced = true;
            completedMutation?.Invoke("LegacySpatialAnchorBindingStore.Revision");
            failure = SpatialAnchorBindingFailure.None;
            return true;
        }
        catch
        {
            if (revisionAdvanced) revision--;
            if (locationAdded) ownerByLocation.Remove(locationId.Value);
            if (ownerAdded) byOwner.Remove(owner.StableKey);
            throw;
        }
    }

    internal void RollbackGenesisBinding(string siteRuntimeId, LocationId locationId)
        => RollbackGenesisBinding(SpatialAnchorOwnerKind.ExplorableSite, siteRuntimeId, locationId);

    internal void RollbackGenesisBinding(
        SpatialAnchorOwnerKind ownerKind, string ownerRuntimeId, LocationId locationId)
    {
        if (connectedWorldWritesSealed)
            throw new InvalidOperationException("Cannot roll back a spatial anchor while Connected World writes are sealed.");
        var owner = new SpatialAnchorOwnerId(ownerKind, ownerRuntimeId);
        if (locationId == null || revision <= 0
            || !byOwner.TryGetValue(owner.StableKey, out SpatialAnchorBinding binding)
            || binding.LocationId != locationId
            || !ownerByLocation.TryGetValue(locationId.Value, out string ownerKey)
            || !string.Equals(ownerKey, owner.StableKey, StringComparison.Ordinal))
            throw new InvalidOperationException("Cannot roll back the exact unpublished spatial anchor binding.");
        byOwner.Remove(owner.StableKey);
        ownerByLocation.Remove(locationId.Value);
        revision--;
    }

    public SpatialAnchorBindingInvariantReport ValidateInvariants()
        => ValidateInvariants(null);

    internal SpatialAnchorBindingInvariantReport ValidateInvariants(
        Func<SpatialAnchorOwnerId, bool> profileGenesisOwnerExists)
    {
        List<string> violations = new List<string>();
        if (revision < 0) violations.Add("Spatial anchor binding revision is negative.");
        if (byOwner.Count != ownerByLocation.Count) violations.Add("Spatial anchor owner and Location indexes have different counts.");
        foreach (SpatialAnchorBinding binding in Bindings)
        {
            if (binding?.OwnerId == null || binding.LocationId == null) { violations.Add("Spatial anchor binding is incomplete."); continue; }
            if (ownerExists != null && !ownerExists(binding.OwnerId)
                && (profileGenesisOwnerExists == null || !profileGenesisOwnerExists(binding.OwnerId)))
                violations.Add("Spatial anchor binding references an unregistered City/Site owner: " + binding.OwnerId.StableKey + ".");
            if (!spatialAuthorityStore.TryGet(binding.LocationId, out _)) violations.Add("Spatial anchor binding references an unregistered Location: " + binding.LocationId.Value + ".");
            if (!ownerByLocation.TryGetValue(binding.LocationId.Value, out string ownerKey) || !string.Equals(ownerKey, binding.OwnerId.StableKey, StringComparison.Ordinal)) violations.Add("Spatial anchor Location index is inconsistent for " + binding.OwnerId.StableKey + ".");
        }
        return new SpatialAnchorBindingInvariantReport(violations);
    }

    internal LegacySpatialAnchorBindingStore Clone(ISpatialLocationLookup targetSpatial, Func<SpatialAnchorOwnerId, bool> targetOwnerExists = null)
    {
        LegacySpatialAnchorBindingStore copy = new LegacySpatialAnchorBindingStore(
            targetSpatial ?? throw new ArgumentNullException(nameof(targetSpatial)),
            targetOwnerExists);
        foreach (SpatialAnchorBinding binding in Bindings)
        {
            if (!targetSpatial.TryGet(new LocationId(binding.LocationId.Value), out _)) throw new ArgumentException("Spatial anchor Location is absent from target SpatialAuthorityStore.", nameof(targetSpatial));
            copy.byOwner.Add(binding.OwnerId.StableKey, new SpatialAnchorBinding(new SpatialAnchorOwnerId(binding.OwnerId.Kind, binding.OwnerId.Value), new LocationId(binding.LocationId.Value)));
            copy.ownerByLocation.Add(binding.LocationId.Value, binding.OwnerId.StableKey);
        }
        copy.revision = revision; copy.connectedWorldWritesSealed = connectedWorldWritesSealed;
        copy.connectedWorldSealOwner = connectedWorldSealOwner;
        copy.connectedWorldSealToken = connectedWorldSealToken; return copy;
    }

    private static bool Succeed(out SpatialAnchorBindingFailure failure) { failure = SpatialAnchorBindingFailure.None; return true; }
    private static bool Fail(SpatialAnchorBindingFailureCode code, string message, out SpatialAnchorBindingFailure failure) { failure = SpatialAnchorBindingFailure.Create(code, message); return false; }
    internal bool CanBindMutationGuard(AuthoritativeMutationGuard guard) => mutationGuardBinding.CanBindTo(guard);
    internal bool TryBindMutationGuard(AuthoritativeMutationGuard guard) => mutationGuardBinding.TryBindTo(guard);
    bool IAuthoritativeMutationGuardBindable.CanBindMutationGuard(AuthoritativeMutationGuard guard) => CanBindMutationGuard(guard);
    bool IAuthoritativeMutationGuardBindable.TryBindMutationGuard(AuthoritativeMutationGuard guard) => TryBindMutationGuard(guard);
}

public sealed class SpatialAnchorBindingInvariantReport
{
    public IReadOnlyList<string> Violations { get; }
    public bool IsValid => Violations.Count == 0;
    internal SpatialAnchorBindingInvariantReport(IEnumerable<string> values) { List<string> result = values == null ? new List<string>() : new List<string>(values); result.Sort(StringComparer.Ordinal); Violations = new ReadOnlyCollection<string>(result); }
}
