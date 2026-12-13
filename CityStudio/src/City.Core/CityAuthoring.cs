using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;

namespace City.Core;

public readonly struct AuthoringDocumentId : IEquatable<AuthoringDocumentId>
{
    private readonly string? _value;
    private AuthoringDocumentId(string value) => _value = value;
    public string Value => _value ?? string.Empty;
    public bool IsValid => TryParse(_value, out _);
    public static AuthoringDocumentId FromGuid(Guid value) => new(value.ToString("D", CultureInfo.InvariantCulture));
    public static bool TryParse(string? value, out AuthoringDocumentId id)
    {
        id = default;
        if (!Guid.TryParseExact(value, "D", out var parsed) ||
            !StringComparer.Ordinal.Equals(value, parsed.ToString("D", CultureInfo.InvariantCulture))) return false;
        id = new AuthoringDocumentId(value!);
        return true;
    }
    public bool Equals(AuthoringDocumentId other) => StringComparer.Ordinal.Equals(Value, other.Value);
    public override bool Equals(object? obj) => obj is AuthoringDocumentId other && Equals(other);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
    public override string ToString() => Value;
    public static bool operator ==(AuthoringDocumentId left, AuthoringDocumentId right) => left.Equals(right);
    public static bool operator !=(AuthoringDocumentId left, AuthoringDocumentId right) => !left.Equals(right);
}

public readonly struct DistrictId : IEquatable<DistrictId>
{
    private const string Prefix = "district/";
    private readonly string? _value;
    private DistrictId(string value) => _value = value;
    public string Value => _value ?? string.Empty;
    public bool IsValid => TryParse(_value, out _);
    public static DistrictId FromGuid(Guid value) => new(Prefix + value.ToString("D", CultureInfo.InvariantCulture));
    public static bool TryParse(string? value, out DistrictId id)
    {
        id = default;
        if (!TypedId.TryValidate(value, Prefix)) return false;
        id = new DistrictId(value!);
        return true;
    }
    public bool Equals(DistrictId other) => StringComparer.Ordinal.Equals(Value, other.Value);
    public override bool Equals(object? obj) => obj is DistrictId other && Equals(other);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
    public override string ToString() => Value;
    public static bool operator ==(DistrictId left, DistrictId right) => left.Equals(right);
    public static bool operator !=(DistrictId left, DistrictId right) => !left.Equals(right);
}

public readonly struct DistrictMembershipId : IEquatable<DistrictMembershipId>
{
    private const string Prefix = "membership/";
    private readonly string? _value;
    private DistrictMembershipId(string value) => _value = value;
    public string Value => _value ?? string.Empty;
    public bool IsValid => TryParse(_value, out _);
    public static DistrictMembershipId FromGuid(Guid value) => new(Prefix + value.ToString("D", CultureInfo.InvariantCulture));
    public static bool TryParse(string? value, out DistrictMembershipId id)
    {
        id = default;
        if (!TypedId.TryValidate(value, Prefix)) return false;
        id = new DistrictMembershipId(value!);
        return true;
    }
    public bool Equals(DistrictMembershipId other) => StringComparer.Ordinal.Equals(Value, other.Value);
    public override bool Equals(object? obj) => obj is DistrictMembershipId other && Equals(other);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
    public override string ToString() => Value;
    public static bool operator ==(DistrictMembershipId left, DistrictMembershipId right) => left.Equals(right);
    public static bool operator !=(DistrictMembershipId left, DistrictMembershipId right) => !left.Equals(right);
}

public readonly struct UseId : IEquatable<UseId>
{
    private const string Prefix = "use/";
    private readonly string? _value;
    private UseId(string value) => _value = value;
    public string Value => _value ?? string.Empty;
    public bool IsValid => TryParse(_value, out _);
    public static UseId FromGuid(Guid value) => new(Prefix + value.ToString("D", CultureInfo.InvariantCulture));
    public static bool TryParse(string? value, out UseId id)
    {
        id = default;
        if (!TypedId.TryValidate(value, Prefix)) return false;
        id = new UseId(value!);
        return true;
    }
    public bool Equals(UseId other) => StringComparer.Ordinal.Equals(Value, other.Value);
    public override bool Equals(object? obj) => obj is UseId other && Equals(other);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
    public override string ToString() => Value;
    public static bool operator ==(UseId left, UseId right) => left.Equals(right);
    public static bool operator !=(UseId left, UseId right) => !left.Equals(right);
}

public readonly struct EstablishmentId : IEquatable<EstablishmentId>
{
    private const string Prefix = "establishment/";
    private readonly string? _value;
    private EstablishmentId(string value) => _value = value;
    public string Value => _value ?? string.Empty;
    public bool IsValid => TryParse(_value, out _);
    public static EstablishmentId FromGuid(Guid value) => new(Prefix + value.ToString("D", CultureInfo.InvariantCulture));
    public static bool TryParse(string? value, out EstablishmentId id)
    {
        id = default;
        if (!TypedId.TryValidate(value, Prefix)) return false;
        id = new EstablishmentId(value!);
        return true;
    }
    public bool Equals(EstablishmentId other) => StringComparer.Ordinal.Equals(Value, other.Value);
    public override bool Equals(object? obj) => obj is EstablishmentId other && Equals(other);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
    public override string ToString() => Value;
    public static bool operator ==(EstablishmentId left, EstablishmentId right) => left.Equals(right);
    public static bool operator !=(EstablishmentId left, EstablishmentId right) => !left.Equals(right);
}

public readonly struct OperatesAtId : IEquatable<OperatesAtId>
{
    private const string Prefix = "operates-at/";
    private readonly string? _value;
    private OperatesAtId(string value) => _value = value;
    public string Value => _value ?? string.Empty;
    public bool IsValid => TryParse(_value, out _);
    public static OperatesAtId FromGuid(Guid value) => new(Prefix + value.ToString("D", CultureInfo.InvariantCulture));
    public static bool TryParse(string? value, out OperatesAtId id)
    {
        id = default;
        if (!TypedId.TryValidate(value, Prefix)) return false;
        id = new OperatesAtId(value!);
        return true;
    }
    public bool Equals(OperatesAtId other) => StringComparer.Ordinal.Equals(Value, other.Value);
    public override bool Equals(object? obj) => obj is OperatesAtId other && Equals(other);
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);
    public override string ToString() => Value;
    public static bool operator ==(OperatesAtId left, OperatesAtId right) => left.Equals(right);
    public static bool operator !=(OperatesAtId left, OperatesAtId right) => !left.Equals(right);
}

public enum DistrictClassification
{
    Residential,
    Commercial,
    Artisan,
    Industrial,
    Administrative
}

public enum EstablishmentKind
{
    Shop,
    Tavern
}

public sealed class AuthoredDistrict
{
    public AuthoredDistrict(DistrictId id, string? name, IEnumerable<DistrictClassification>? classifications)
    {
        Id = id;
        Name = name;
        Classifications = new ReadOnlyCollection<DistrictClassification>((classifications ?? Enumerable.Empty<DistrictClassification>())
            .OrderBy(AuthoringText.ClassificationCode, StringComparer.Ordinal).ToArray());
    }
    public DistrictId Id { get; }
    public string? Name { get; }
    public IReadOnlyList<DistrictClassification> Classifications { get; }
}

public sealed class AuthoredDistrictMembership
{
    public AuthoredDistrictMembership(DistrictMembershipId id, DistrictId districtId, string? blockId)
    {
        Id = id;
        DistrictId = districtId;
        BlockId = blockId;
    }
    public DistrictMembershipId Id { get; }
    public DistrictId DistrictId { get; }
    public string? BlockId { get; }
}

public readonly struct InitialDistrictMembership
{
    public InitialDistrictMembership(DistrictMembershipId membershipId, string? blockId)
    {
        MembershipId = membershipId;
        BlockId = blockId;
    }
    public DistrictMembershipId MembershipId { get; }
    public string? BlockId { get; }
}

public sealed class BuildingDetails
{
    public BuildingDetails(string? buildingId, string? name, string? description)
    {
        BuildingId = buildingId;
        Name = name;
        Description = description;
    }
    public string? BuildingId { get; }
    public string? Name { get; }
    public string? Description { get; }
}

public sealed class AuthoredUse
{
    public AuthoredUse(UseId id, string? buildingId, string? purpose, string? description)
    {
        Id = id;
        BuildingId = buildingId;
        Purpose = purpose;
        Description = description;
    }
    public UseId Id { get; }
    public string? BuildingId { get; }
    public string? Purpose { get; }
    public string? Description { get; }
}

public sealed class AuthoredEstablishment
{
    public AuthoredEstablishment(EstablishmentId id, string? name, EstablishmentKind kind, string? description)
    {
        Id = id;
        Name = name;
        Kind = kind;
        Description = description;
    }
    public EstablishmentId Id { get; }
    public string? Name { get; }
    public EstablishmentKind Kind { get; }
    public string? Description { get; }
}

public sealed class AuthoredOperatesAt
{
    public AuthoredOperatesAt(OperatesAtId id, EstablishmentId establishmentId, string? buildingId)
    {
        Id = id;
        EstablishmentId = establishmentId;
        BuildingId = buildingId;
    }
    public OperatesAtId Id { get; }
    public EstablishmentId EstablishmentId { get; }
    public string? BuildingId { get; }
}

public sealed class AuthoringResult
{
    private AuthoringResult(AuthoringSnapshot? snapshot, CityDiagnostic? error)
    {
        Snapshot = snapshot;
        Error = error;
    }
    public AuthoringSnapshot? Snapshot { get; }
    public CityDiagnostic? Error { get; }
    public bool Succeeded => Snapshot is not null && Error is null;
    internal static AuthoringResult Success(AuthoringSnapshot snapshot) => new(snapshot, null);
    internal static AuthoringResult Failure(string code, string pointer, string message, AuthoringSnapshot? unchanged = null) =>
        new(unchanged, new CityDiagnostic(code, pointer, message));
}

public sealed class AuthoringSnapshot
{
    private AuthoringSnapshot(
        CityDocument baseSnapshot,
        string baseResultSha256,
        AuthoringDocumentId authoringDocumentId,
        long revision,
        IReadOnlyList<AuthoredDistrict> districts,
        IReadOnlyList<AuthoredDistrictMembership> districtMemberships,
        IReadOnlyList<BuildingDetails> buildingDetails,
        IReadOnlyList<AuthoredUse> uses,
        IReadOnlyList<AuthoredEstablishment> establishments,
        IReadOnlyList<AuthoredOperatesAt> operatesAt)
    {
        BaseSnapshot = baseSnapshot;
        BaseDocumentId = baseSnapshot.DocumentId!;
        BaseResultSha256 = baseResultSha256;
        AuthoringDocumentId = authoringDocumentId;
        Revision = revision;
        Districts = districts;
        DistrictMemberships = districtMemberships;
        BuildingDetails = buildingDetails;
        Uses = uses;
        Establishments = establishments;
        OperatesAt = operatesAt;
    }

    public CityDocument BaseSnapshot { get; }
    public string BaseDocumentId { get; }
    public string BaseResultSha256 { get; }
    public AuthoringDocumentId AuthoringDocumentId { get; }
    public long Revision { get; }
    public IReadOnlyList<AuthoredDistrict> Districts { get; }
    public IReadOnlyList<AuthoredDistrictMembership> DistrictMemberships { get; }
    public IReadOnlyList<BuildingDetails> BuildingDetails { get; }
    public IReadOnlyList<AuthoredUse> Uses { get; }
    public IReadOnlyList<AuthoredEstablishment> Establishments { get; }
    public IReadOnlyList<AuthoredOperatesAt> OperatesAt { get; }

    internal static AuthoringResult TryCreate(
        CityDocument? baseSnapshot,
        string? baseResultSha256,
        AuthoringDocumentId authoringDocumentId,
        IEnumerable<AuthoredDistrict>? districts = null,
        IEnumerable<AuthoredDistrictMembership>? districtMemberships = null,
        IEnumerable<BuildingDetails>? buildingDetails = null,
        IEnumerable<AuthoredUse>? uses = null,
        IEnumerable<AuthoredEstablishment>? establishments = null,
        IEnumerable<AuthoredOperatesAt>? operatesAt = null) =>
        TryCreateAtRevision(baseSnapshot, baseResultSha256, authoringDocumentId, 0, districts, districtMemberships,
            buildingDetails, uses, establishments, operatesAt, null);

    internal static AuthoringResult TryCreateAtRevision(
        CityDocument? baseSnapshot,
        string? baseResultSha256,
        AuthoringDocumentId authoringDocumentId,
        long revision,
        IEnumerable<AuthoredDistrict>? districts,
        IEnumerable<AuthoredDistrictMembership>? districtMemberships,
        IEnumerable<BuildingDetails>? buildingDetails,
        IEnumerable<AuthoredUse>? uses,
        IEnumerable<AuthoredEstablishment>? establishments,
        IEnumerable<AuthoredOperatesAt>? operatesAt,
        AuthoringSnapshot? unchanged)
    {
        if (baseSnapshot is null) return AuthoringResult.Failure("city.authoring-base-invalid", "/base", "A City v1 base snapshot is required.", unchanged);
        var cityValidation = CityValidator.Validate(baseSnapshot);
        if (!cityValidation.Succeeded)
            return AuthoringResult.Failure("city.authoring-base-invalid", cityValidation.Error!.Pointer, cityValidation.Error.Message, unchanged);
        if (!AuthoringDocumentId.TryParse(authoringDocumentId.Value, out _) ||
            !AuthoringText.IsLowerSha256(baseResultSha256) || revision < 0)
            return AuthoringResult.Failure("city.authoring-invalid-identity", "/authoring", "The authoring identity, base digest, or revision is invalid.", unchanged);

        var districtList = (districts ?? Enumerable.Empty<AuthoredDistrict>()).OrderBy(item => item?.Id.Value, StringComparer.Ordinal).ToArray();
        var membershipList = (districtMemberships ?? Enumerable.Empty<AuthoredDistrictMembership>()).OrderBy(item => item?.Id.Value, StringComparer.Ordinal).ToArray();
        var buildingList = (buildingDetails ?? Enumerable.Empty<BuildingDetails>()).OrderBy(item => item?.BuildingId, StringComparer.Ordinal).ToArray();
        var useList = (uses ?? Enumerable.Empty<AuthoredUse>()).OrderBy(item => item?.Id.Value, StringComparer.Ordinal).ToArray();
        var establishmentList = (establishments ?? Enumerable.Empty<AuthoredEstablishment>()).OrderBy(item => item?.Id.Value, StringComparer.Ordinal).ToArray();
        var relationList = (operatesAt ?? Enumerable.Empty<AuthoredOperatesAt>()).OrderBy(item => item?.Id.Value, StringComparer.Ordinal).ToArray();

        var validation = AuthoringValidator.Validate(baseSnapshot, authoringDocumentId, revision,
            districtList, membershipList, buildingList, useList, establishmentList, relationList);
        if (validation is not null)
            return AuthoringResult.Failure(validation.Code, validation.Pointer, validation.Message, unchanged);

        var snapshot = new AuthoringSnapshot(
            baseSnapshot,
            baseResultSha256!,
            authoringDocumentId,
            revision,
            new ReadOnlyCollection<AuthoredDistrict>(districtList),
            new ReadOnlyCollection<AuthoredDistrictMembership>(membershipList),
            new ReadOnlyCollection<BuildingDetails>(buildingList),
            new ReadOnlyCollection<AuthoredUse>(useList),
            new ReadOnlyCollection<AuthoredEstablishment>(establishmentList),
            new ReadOnlyCollection<AuthoredOperatesAt>(relationList));
        return AuthoringResult.Success(snapshot);
    }
}

internal static class TypedId
{
    public static bool TryValidate(string? value, string prefix)
    {
        if (value is null || !value.StartsWith(prefix, StringComparison.Ordinal)) return false;
        return Guid.TryParseExact(value.Substring(prefix.Length), "D", out var parsed) &&
               StringComparer.Ordinal.Equals(value.Substring(prefix.Length), parsed.ToString("D", CultureInfo.InvariantCulture));
    }
}

internal static class AuthoringText
{
    public static bool IsLowerSha256(string? value)
    {
        if (value is null || value.Length != 64) return false;
        foreach (var character in value)
            if (!((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f'))) return false;
        return true;
    }

    public static bool IsCanonical(string? value, int maximumScalars, bool allowEmpty = false)
    {
        if (value is null) return false;
        if (value.Length == 0) return allowEmpty;
        if (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1]))) return false;
        try
        {
            if (!StringComparer.Ordinal.Equals(value, value.Normalize(NormalizationForm.FormC))) return false;
        }
        catch (ArgumentException)
        {
            return false;
        }

        var scalars = 0;
        for (var index = 0; index < value.Length; index++)
        {
            var current = value[index];
            if (char.IsHighSurrogate(current))
            {
                if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1])) return false;
                var category = CharUnicodeInfo.GetUnicodeCategory(value, index);
                if (category == UnicodeCategory.Control) return false;
                index++;
            }
            else
            {
                if (char.IsLowSurrogate(current) || char.GetUnicodeCategory(current) == UnicodeCategory.Control) return false;
            }
            scalars++;
            if (scalars > maximumScalars) return false;
        }
        return true;
    }

    public static string ClassificationCode(DistrictClassification value) => value switch
    {
        DistrictClassification.Residential => "residential",
        DistrictClassification.Commercial => "commercial",
        DistrictClassification.Artisan => "artisan",
        DistrictClassification.Industrial => "industrial",
        DistrictClassification.Administrative => "administrative",
        _ => string.Empty
    };

    public static bool TryParseClassification(string? code, out DistrictClassification value)
    {
        value = code switch
        {
            "residential" => DistrictClassification.Residential,
            "commercial" => DistrictClassification.Commercial,
            "artisan" => DistrictClassification.Artisan,
            "industrial" => DistrictClassification.Industrial,
            "administrative" => DistrictClassification.Administrative,
            _ => (DistrictClassification)(-1)
        };
        return (int)value >= 0;
    }
}

internal static class AuthoringValidator
{
    public static CityDiagnostic? Validate(
        CityDocument city,
        AuthoringDocumentId authoringDocumentId,
        long revision,
        IReadOnlyList<AuthoredDistrict> districts,
        IReadOnlyList<AuthoredDistrictMembership> memberships,
        IReadOnlyList<BuildingDetails> buildingDetails,
        IReadOnlyList<AuthoredUse> uses,
        IReadOnlyList<AuthoredEstablishment> establishments,
        IReadOnlyList<AuthoredOperatesAt> operatesAt)
    {
        if (!authoringDocumentId.IsValid || revision < 0 || city.DocumentId is null)
            return Error("city.authoring-invalid-identity", "/authoring", "The authoring identity or revision is invalid.");

        var blocks = new HashSet<string>(city.Blocks.Select(item => item.Id!), StringComparer.Ordinal);
        var buildings = new HashSet<string>(city.Buildings.Select(item => item.Id!), StringComparer.Ordinal);
        var districtIds = new HashSet<DistrictId>();
        foreach (var district in districts)
        {
            if (district is null || !district.Id.IsValid || !districtIds.Add(district.Id))
                return Error("city.authoring-invalid-record", "/authored/districts", "A District has an invalid or duplicate typed ID.");
            if (!AuthoringText.IsCanonical(district.Name, 120))
                return Error("city.authoring-invalid-value", "/authored/districts", "A District name must be canonical text of 1–120 Unicode scalar values.");
            var codes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var classification in district.Classifications)
            {
                var code = AuthoringText.ClassificationCode(classification);
                if (code.Length == 0 || !codes.Add(code))
                    return Error("city.authoring-invalid-value", "/authored/districts/classifications", "Classifications must be known, unique codes.");
            }
        }

        var membershipIds = new HashSet<DistrictMembershipId>();
        var districtBlockPairs = new HashSet<string>(StringComparer.Ordinal);
        var membershipCounts = new Dictionary<DistrictId, int>();
        foreach (var membership in memberships)
        {
            if (membership is null || !membership.Id.IsValid || !membershipIds.Add(membership.Id))
                return Error("city.authoring-invalid-record", "/authored/districtMemberships", "A DistrictMembership has an invalid or duplicate typed ID.");
            if (!districtIds.Contains(membership.DistrictId) || membership.BlockId is null || !blocks.Contains(membership.BlockId))
                return Error("city.authoring-invalid-reference", "/authored/districtMemberships", "A DistrictMembership must reference an existing District and City Block.");
            var pair = membership.DistrictId.Value + "\n" + membership.BlockId;
            if (!districtBlockPairs.Add(pair))
                return Error("city.authoring-duplicate-edge", "/authored/districtMemberships", "A District–Block pair may appear only once.");
            membershipCounts[membership.DistrictId] = membershipCounts.TryGetValue(membership.DistrictId, out var count) ? count + 1 : 1;
        }
        foreach (var districtId in districtIds)
            if (!membershipCounts.TryGetValue(districtId, out var count) || count == 0)
                return Error("city.authoring-empty-district", "/authored/districtMemberships", "Every persisted District must contain at least one Block.");

        var detailBuildings = new HashSet<string>(StringComparer.Ordinal);
        foreach (var details in buildingDetails)
        {
            if (details is null || details.BuildingId is null || !buildings.Contains(details.BuildingId) || !detailBuildings.Add(details.BuildingId))
                return Error("city.authoring-invalid-reference", "/authored/buildingDetails", "BuildingDetails must have a unique reference to an existing City Building.");
            if (details.Name is null && details.Description is null)
                return Error("city.authoring-invalid-value", "/authored/buildingDetails", "BuildingDetails must contain a name, a description, or both.");
            if (details.Name is not null && !AuthoringText.IsCanonical(details.Name, 120))
                return Error("city.authoring-invalid-value", "/authored/buildingDetails/name", "A Building name must be canonical text of 1–120 Unicode scalar values.");
            if (details.Description is not null && !AuthoringText.IsCanonical(details.Description, 2048))
                return Error("city.authoring-invalid-value", "/authored/buildingDetails/description", "A description must be canonical text of 1–2048 Unicode scalar values.");
        }

        var useIds = new HashSet<UseId>();
        foreach (var use in uses)
        {
            if (use is null || !use.Id.IsValid || !useIds.Add(use.Id))
                return Error("city.authoring-invalid-record", "/authored/uses", "A Use has an invalid or duplicate typed ID.");
            if (use.BuildingId is null || !buildings.Contains(use.BuildingId))
                return Error("city.authoring-invalid-reference", "/authored/uses/buildingId", "A Use must reference an existing City Building.");
            if (!AuthoringText.IsCanonical(use.Purpose, 80))
                return Error("city.authoring-invalid-value", "/authored/uses/purpose", "A Use purpose must be canonical text of 1–80 Unicode scalar values.");
            if (use.Description is not null && !AuthoringText.IsCanonical(use.Description, 2048))
                return Error("city.authoring-invalid-value", "/authored/uses/description", "A description must be canonical text of 1–2048 Unicode scalar values.");
        }

        var establishmentIds = new HashSet<EstablishmentId>();
        foreach (var establishment in establishments)
        {
            if (establishment is null || !establishment.Id.IsValid || !establishmentIds.Add(establishment.Id))
                return Error("city.authoring-invalid-record", "/authored/establishments", "An Establishment has an invalid or duplicate typed ID.");
            if (!AuthoringText.IsCanonical(establishment.Name, 120))
                return Error("city.authoring-invalid-value", "/authored/establishments/name", "An Establishment name must be canonical text of 1–120 Unicode scalar values.");
            if (establishment.Kind is not EstablishmentKind.Shop and not EstablishmentKind.Tavern)
                return Error("city.authoring-invalid-value", "/authored/establishments/kind", "Establishment kind must be shop or tavern.");
            if (establishment.Description is not null && !AuthoringText.IsCanonical(establishment.Description, 2048))
                return Error("city.authoring-invalid-value", "/authored/establishments/description", "A description must be canonical text of 1–2048 Unicode scalar values.");
        }

        var operatesAtIds = new HashSet<OperatesAtId>();
        var establishmentBuildingPairs = new HashSet<string>(StringComparer.Ordinal);
        foreach (var relation in operatesAt)
        {
            if (relation is null || !relation.Id.IsValid || !operatesAtIds.Add(relation.Id))
                return Error("city.authoring-invalid-record", "/authored/operatesAt", "An OperatesAt relation has an invalid or duplicate typed ID.");
            if (!establishmentIds.Contains(relation.EstablishmentId) || relation.BuildingId is null || !buildings.Contains(relation.BuildingId))
                return Error("city.authoring-invalid-reference", "/authored/operatesAt", "An OperatesAt relation must reference an existing Establishment and City Building.");
            if (!establishmentBuildingPairs.Add(relation.EstablishmentId.Value + "\n" + relation.BuildingId))
                return Error("city.authoring-duplicate-edge", "/authored/operatesAt", "An Establishment–Building pair may appear only once.");
        }

        return null;
    }

    private static CityDiagnostic Error(string code, string pointer, string message) => new(code, pointer, message);
}
