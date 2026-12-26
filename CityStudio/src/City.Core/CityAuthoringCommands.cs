namespace City.Core;

/// <summary>Pure immutable transformations over the exact City and authoring snapshots supplied by the caller.</summary>
public static class CityAuthoringCommands
{
    public static AuthoringResult CreateDistrict(
        CityDocument city,
        AuthoringSnapshot current,
        DistrictId districtId,
        string? name,
        IEnumerable<DistrictClassification>? classifications,
        IEnumerable<InitialDistrictMembership>? initialMemberships)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var initial = (initialMemberships ?? Enumerable.Empty<InitialDistrictMembership>()).ToArray();
        if (initial.Length == 0)
            return Fail(current, "city.authoring-empty-district", "/initialMemberships", "A District must be created with at least one existing Block.");
        var next = new WorkingSet(current);
        next.Districts.Add(new AuthoredDistrict(districtId, name, classifications));
        foreach (var membership in initial)
            next.DistrictMemberships.Add(new AuthoredDistrictMembership(membership.MembershipId, districtId, membership.BlockId));
        return Complete(city, current, next);
    }

    public static AuthoringResult EditDistrict(
        CityDocument city,
        AuthoringSnapshot current,
        DistrictId districtId,
        string? name,
        IEnumerable<DistrictClassification>? classifications)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var index = current.Districts.ToList().FindIndex(item => item.Id == districtId);
        if (index < 0) return Fail(current, "city.authoring-not-found", "/districtId", "The District no longer exists in this authoring snapshot.");
        var next = new WorkingSet(current);
        next.Districts[index] = new AuthoredDistrict(districtId, name, classifications);
        return Complete(city, current, next);
    }

    public static AuthoringResult LinkBlockToDistrict(
        CityDocument city,
        AuthoringSnapshot current,
        DistrictMembershipId membershipId,
        DistrictId districtId,
        string? blockId)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        next.DistrictMemberships.Add(new AuthoredDistrictMembership(membershipId, districtId, blockId));
        return Complete(city, current, next);
    }

    public static AuthoringResult UnlinkBlockFromDistrict(CityDocument city, AuthoringSnapshot current, DistrictMembershipId membershipId)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        var removed = next.DistrictMemberships.RemoveAll(item => item.Id == membershipId);
        if (removed == 0) return Fail(current, "city.authoring-not-found", "/membershipId", "The District membership no longer exists.");
        return Complete(city, current, next);
    }

    public static AuthoringResult DeleteDistrict(
        CityDocument city,
        AuthoringSnapshot current,
        DistrictId districtId,
        IEnumerable<DistrictMembershipId>? membershipIds)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        if (!current.Districts.Any(item => item.Id == districtId))
            return Fail(current, "city.authoring-not-found", "/districtId", "The District no longer exists in this authoring snapshot.");
        var supplied = (membershipIds ?? Enumerable.Empty<DistrictMembershipId>()).ToArray();
        var expected = current.DistrictMemberships.Where(item => item.DistrictId == districtId).Select(item => item.Id).ToArray();
        if (supplied.Length != supplied.Distinct().Count() || supplied.Length != expected.Length || !supplied.ToHashSet().SetEquals(expected))
            return Fail(current, "city.authoring-incomplete-delete", "/membershipIds", "Deleting a District must include exactly all of its membership edges.");
        var next = new WorkingSet(current);
        next.Districts.RemoveAll(item => item.Id == districtId);
        next.DistrictMemberships.RemoveAll(item => item.DistrictId == districtId);
        return Complete(city, current, next);
    }

    public static AuthoringResult SetBuildingDetails(
        CityDocument city,
        AuthoringSnapshot current,
        string? buildingId,
        string? name,
        string? description)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        if (buildingId is null || !city.Buildings.Any(item => StringComparer.Ordinal.Equals(item.Id, buildingId)))
            return Fail(current, "city.authoring-invalid-reference", "/buildingId", "BuildingDetails must target an existing City Building.");
        var next = new WorkingSet(current);
        next.BuildingDetails.RemoveAll(item => StringComparer.Ordinal.Equals(item.BuildingId, buildingId));
        name = NormalizeOptional(name);
        description = NormalizeOptional(description);
        if (name is not null || description is not null)
            next.BuildingDetails.Add(new BuildingDetails(buildingId, name, description));
        return Complete(city, current, next);
    }

    public static AuthoringResult CreateUse(CityDocument city, AuthoringSnapshot current, UseId useId, string? buildingId, string? purpose, string? description = null)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        next.Uses.Add(new AuthoredUse(useId, buildingId, purpose, NormalizeOptional(description)));
        return Complete(city, current, next);
    }

    public static AuthoringResult EditUse(CityDocument city, AuthoringSnapshot current, UseId useId, string? purpose, string? description = null)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var index = current.Uses.ToList().FindIndex(item => item.Id == useId);
        if (index < 0) return Fail(current, "city.authoring-not-found", "/useId", "The Use no longer exists in this authoring snapshot.");
        var old = current.Uses[index];
        var next = new WorkingSet(current);
        next.Uses[index] = new AuthoredUse(useId, old.BuildingId, purpose, NormalizeOptional(description));
        return Complete(city, current, next);
    }

    public static AuthoringResult RemoveUse(CityDocument city, AuthoringSnapshot current, UseId useId)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        if (next.Uses.RemoveAll(item => item.Id == useId) == 0)
            return Fail(current, "city.authoring-not-found", "/useId", "The Use no longer exists in this authoring snapshot.");
        return Complete(city, current, next);
    }

    public static AuthoringResult CreateEstablishment(
        CityDocument city,
        AuthoringSnapshot current,
        EstablishmentId establishmentId,
        string? name,
        EstablishmentKind kind,
        string? description = null)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        next.Establishments.Add(new AuthoredEstablishment(establishmentId, name, kind, NormalizeOptional(description)));
        return Complete(city, current, next);
    }

    public static AuthoringResult EditEstablishment(
        CityDocument city,
        AuthoringSnapshot current,
        EstablishmentId establishmentId,
        string? name,
        EstablishmentKind kind,
        string? description = null)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var index = current.Establishments.ToList().FindIndex(item => item.Id == establishmentId);
        if (index < 0) return Fail(current, "city.authoring-not-found", "/establishmentId", "The Establishment no longer exists in this authoring snapshot.");
        var next = new WorkingSet(current);
        next.Establishments[index] = new AuthoredEstablishment(establishmentId, name, kind, NormalizeOptional(description));
        return Complete(city, current, next);
    }

    public static AuthoringResult LinkEstablishmentToBuilding(
        CityDocument city,
        AuthoringSnapshot current,
        OperatesAtId relationId,
        EstablishmentId establishmentId,
        string? buildingId)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        next.OperatesAt.Add(new AuthoredOperatesAt(relationId, establishmentId, buildingId));
        return Complete(city, current, next);
    }

    public static AuthoringResult UnlinkEstablishmentFromBuilding(CityDocument city, AuthoringSnapshot current, OperatesAtId relationId)
    {
        var rejected = CheckPair(city, current);
        if (rejected is not null) return rejected;
        var next = new WorkingSet(current);
        if (next.OperatesAt.RemoveAll(item => item.Id == relationId) == 0)
            return Fail(current, "city.authoring-not-found", "/relationId", "The Establishment–Building link no longer exists.");
        return Complete(city, current, next);
    }

    private static AuthoringResult Complete(CityDocument city, AuthoringSnapshot current, WorkingSet next)
    {
        long revision;
        try { revision = checked(current.Revision + 1); }
        catch (OverflowException) { return Fail(current, "city.authoring-revision-overflow", "/revision", "The authored revision cannot advance further."); }
        return AuthoringSnapshot.TryCreateAtRevision(city, current.BaseResultSha256, current.AuthoringDocumentId, revision,
            next.Districts, next.DistrictMemberships, next.BuildingDetails, next.Uses, next.Establishments, next.OperatesAt, current);
    }

    private static AuthoringResult? CheckPair(CityDocument? city, AuthoringSnapshot? current)
    {
        if (city is null || current is null)
            return AuthoringResult.Failure("city.authoring-stale-pair", "/snapshot", "The active City and authoring snapshots are required.", current);
        if (!ReferenceEquals(city, current.BaseSnapshot) || !StringComparer.Ordinal.Equals(city.DocumentId, current.BaseDocumentId))
            return AuthoringResult.Failure("city.authoring-stale-pair", "/snapshot", "This action belongs to a different City snapshot instance.", current);
        var validation = CityValidator.Validate(city);
        return validation.Succeeded
            ? null
            : AuthoringResult.Failure("city.authoring-base-invalid", validation.Error!.Pointer, validation.Error.Message, current);
    }

    private static AuthoringResult Fail(AuthoringSnapshot current, string code, string pointer, string message) =>
        AuthoringResult.Failure(code, pointer, message, current);

    private static string? NormalizeOptional(string? value) => string.IsNullOrEmpty(value) ? null : value;

    private sealed class WorkingSet
    {
        public WorkingSet(AuthoringSnapshot source)
        {
            Districts = source.Districts.ToList();
            DistrictMemberships = source.DistrictMemberships.ToList();
            BuildingDetails = source.BuildingDetails.ToList();
            Uses = source.Uses.ToList();
            Establishments = source.Establishments.ToList();
            OperatesAt = source.OperatesAt.ToList();
        }
        public List<AuthoredDistrict> Districts { get; }
        public List<AuthoredDistrictMembership> DistrictMemberships { get; }
        public List<BuildingDetails> BuildingDetails { get; }
        public List<AuthoredUse> Uses { get; }
        public List<AuthoredEstablishment> Establishments { get; }
        public List<AuthoredOperatesAt> OperatesAt { get; }
    }
}
