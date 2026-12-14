using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

[TestFixture]
public sealed class CityAuthoringTests
{
    private static readonly AuthoringDocumentId DocumentId = AuthoringDocumentId.FromGuid(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private static CityDocument Generate(long seed = 0) => CityGenerator.TryGenerate(seed).Document!;

    private static AuthoringSnapshot Empty(CityDocument city)
    {
        var encoded = CityAuthoringCodec.TryCreateEmpty(city, DocumentId);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        return encoded.Snapshot!;
    }

    private static DistrictId District(int value) => DistrictId.FromGuid(GuidFor(value));
    private static DistrictMembershipId Membership(int value) => DistrictMembershipId.FromGuid(GuidFor(value));
    private static UseId Use(int value) => UseId.FromGuid(GuidFor(value));
    private static EstablishmentId Establishment(int value) => EstablishmentId.FromGuid(GuidFor(value));
    private static OperatesAtId OperatesAt(int value) => OperatesAtId.FromGuid(GuidFor(value));
    private static Guid GuidFor(int value) => Guid.Parse("00000000-0000-0000-0000-" + value.ToString("D12", System.Globalization.CultureInfo.InvariantCulture));

    [Test]
    public void EditDistrict_replaces_metadata_and_clears_classifications_without_replacing_ids_or_edges()
    {
        var city = Generate();
        var initial = Empty(city);
        var districtId = District(1);
        var membershipA = Membership(1);
        var membershipB = Membership(2);
        var created = CityAuthoringCommands.CreateDistrict(city, initial, districtId, "Old Quarter",
            new[] { DistrictClassification.Commercial }, new[]
            {
                new InitialDistrictMembership(membershipA, "b-0-0"),
                new InitialDistrictMembership(membershipB, "b-0-1")
            });
        Assert.That(created.Succeeded, Is.True, created.Error?.Message);
        var beforeEdges = created.Snapshot!.DistrictMemberships.Select(item => (item.Id, item.DistrictId, item.BlockId)).ToArray();

        var renamed = CityAuthoringCommands.EditDistrict(city, created.Snapshot, districtId, "Market Ward",
            new[] { DistrictClassification.Artisan, DistrictClassification.Residential });
        Assert.That(renamed.Succeeded, Is.True, renamed.Error?.Message);
        Assert.That(renamed.Snapshot!.Districts.Single().Name, Is.EqualTo("Market Ward"));
        Assert.That(renamed.Snapshot.Districts.Single().Classifications, Is.EquivalentTo(new[] { DistrictClassification.Artisan, DistrictClassification.Residential }));
        Assert.That(renamed.Snapshot.Districts.Single().Id, Is.EqualTo(districtId));
        Assert.That(renamed.Snapshot.DistrictMemberships.Select(item => (item.Id, item.DistrictId, item.BlockId)), Is.EqualTo(beforeEdges));

        var cleared = CityAuthoringCommands.EditDistrict(city, renamed.Snapshot, districtId, "Market Ward", Array.Empty<DistrictClassification>());
        Assert.That(cleared.Succeeded, Is.True, cleared.Error?.Message);
        Assert.That(cleared.Snapshot!.Districts.Single().Classifications, Is.Empty);
        Assert.That(cleared.Snapshot.Districts.Single().Id, Is.EqualTo(districtId));
        Assert.That(cleared.Snapshot.DistrictMemberships.Select(item => (item.Id, item.DistrictId, item.BlockId)), Is.EqualTo(beforeEdges));

        var rejected = CityAuthoringCommands.EditDistrict(city, cleared.Snapshot, districtId, " Invalid ", Array.Empty<DistrictClassification>());
        Assert.That(rejected.Succeeded, Is.False);
        Assert.That(rejected.Snapshot, Is.SameAs(cleared.Snapshot));
        Assert.That(rejected.Snapshot!.Revision, Is.EqualTo(cleared.Snapshot.Revision));
        Assert.That(rejected.Snapshot.Districts.Single().Name, Is.EqualTo("Market Ward"));
    }

    [Test]
    public void CreateDistrict_rejects_missing_or_duplicate_initial_memberships_atomically()
    {
        var city = Generate();
        var initial = Empty(city);
        var id = District(3);

        var noBlocks = CityAuthoringCommands.CreateDistrict(city, initial, id, "No Blocks", null, Array.Empty<InitialDistrictMembership>());
        Assert.That(noBlocks.Succeeded, Is.False);
        Assert.That(noBlocks.Snapshot, Is.SameAs(initial));

        var repeatedId = Membership(3);
        var duplicateMembershipId = CityAuthoringCommands.CreateDistrict(city, initial, id, "Duplicate IDs", null, new[]
        {
            new InitialDistrictMembership(repeatedId, "b-0-0"),
            new InitialDistrictMembership(repeatedId, "b-0-1")
        });
        Assert.That(duplicateMembershipId.Succeeded, Is.False);
        Assert.That(duplicateMembershipId.Snapshot, Is.SameAs(initial));

        var duplicateBlock = CityAuthoringCommands.CreateDistrict(city, initial, id, "Duplicate Blocks", null, new[]
        {
            new InitialDistrictMembership(Membership(4), "b-0-0"),
            new InitialDistrictMembership(Membership(5), "b-0-0")
        });
        Assert.That(duplicateBlock.Succeeded, Is.False);
        Assert.That(duplicateBlock.Snapshot, Is.SameAs(initial));

        var unknownBlock = CityAuthoringCommands.CreateDistrict(city, initial, id, "Unknown", null, new[]
        {
            new InitialDistrictMembership(Membership(6), "b-9-9")
        });
        Assert.That(unknownBlock.Succeeded, Is.False);
        Assert.That(unknownBlock.Snapshot, Is.SameAs(initial));
        Assert.That(initial.Revision, Is.Zero);
        Assert.That(initial.Districts, Is.Empty);
        Assert.That(initial.DistrictMemberships, Is.Empty);
    }

    [Test]
    public void Last_membership_removal_is_rejected_and_district_deletion_requires_exact_edges()
    {
        var city = Generate();
        var initial = Empty(city);
        var districtId = District(10);
        var onlyMembership = Membership(10);
        var created = CityAuthoringCommands.CreateDistrict(city, initial, districtId, "Harbor", null, new[]
        {
            new InitialDistrictMembership(onlyMembership, "b-0-0")
        });
        Assert.That(created.Succeeded, Is.True, created.Error?.Message);
        var createdSnapshot = created.Snapshot!;

        var lastRemoval = CityAuthoringCommands.UnlinkBlockFromDistrict(city, createdSnapshot, onlyMembership);
        Assert.That(lastRemoval.Succeeded, Is.False);
        Assert.That(lastRemoval.Snapshot, Is.SameAs(createdSnapshot));
        Assert.That(lastRemoval.Snapshot!.DistrictMemberships, Has.Count.EqualTo(1));

        var incompleteDelete = CityAuthoringCommands.DeleteDistrict(city, createdSnapshot, districtId, Array.Empty<DistrictMembershipId>());
        Assert.That(incompleteDelete.Succeeded, Is.False);
        Assert.That(incompleteDelete.Snapshot, Is.SameAs(createdSnapshot));

        var deleted = CityAuthoringCommands.DeleteDistrict(city, createdSnapshot, districtId, new[] { onlyMembership });
        Assert.That(deleted.Succeeded, Is.True, deleted.Error?.Message);
        Assert.That(deleted.Snapshot!.Districts, Is.Empty);
        Assert.That(deleted.Snapshot.DistrictMemberships, Is.Empty);
    }

    [Test]
    public void Districts_may_overlap_and_buildings_and_establishments_have_independent_many_to_many_links()
    {
        var city = Generate();
        var snapshot = Empty(city);
        var firstDistrict = CityAuthoringCommands.CreateDistrict(city, snapshot, District(20), "North", null, new[]
        {
            new InitialDistrictMembership(Membership(20), "b-0-0")
        });
        Assert.That(firstDistrict.Succeeded, Is.True, firstDistrict.Error?.Message);
        var secondDistrict = CityAuthoringCommands.CreateDistrict(city, firstDistrict.Snapshot!, District(21), "Market", null, new[]
        {
            new InitialDistrictMembership(Membership(21), "b-0-0")
        });
        Assert.That(secondDistrict.Succeeded, Is.True, secondDistrict.Error?.Message);

        var building = "f-0-0-0-0";
        var firstUse = CityAuthoringCommands.CreateUse(city, secondDistrict.Snapshot!, Use(20), building, "residence");
        Assert.That(firstUse.Succeeded, Is.True, firstUse.Error?.Message);
        var secondUse = CityAuthoringCommands.CreateUse(city, firstUse.Snapshot!, Use(21), building, "workshop");
        Assert.That(secondUse.Succeeded, Is.True, secondUse.Error?.Message);
        var unlinked = CityAuthoringCommands.CreateEstablishment(city, secondUse.Snapshot!, Establishment(20), "Wagonwright", EstablishmentKind.Shop);
        Assert.That(unlinked.Succeeded, Is.True, unlinked.Error?.Message);
        Assert.That(unlinked.Snapshot!.OperatesAt, Is.Empty);
        var linkedA = CityAuthoringCommands.LinkEstablishmentToBuilding(city, unlinked.Snapshot, OperatesAt(20), Establishment(20), building);
        Assert.That(linkedA.Succeeded, Is.True, linkedA.Error?.Message);
        var linkedB = CityAuthoringCommands.LinkEstablishmentToBuilding(city, linkedA.Snapshot!, OperatesAt(21), Establishment(20), "f-0-0-0-1");
        Assert.That(linkedB.Succeeded, Is.True, linkedB.Error?.Message);
        Assert.That(linkedB.Snapshot!.Uses, Has.Count.EqualTo(2));
        Assert.That(linkedB.Snapshot.OperatesAt, Has.Count.EqualTo(2));

        var duplicatePair = CityAuthoringCommands.LinkEstablishmentToBuilding(city, linkedB.Snapshot, OperatesAt(22), Establishment(20), building);
        Assert.That(duplicatePair.Succeeded, Is.False);
        Assert.That(duplicatePair.Snapshot, Is.SameAs(linkedB.Snapshot));
        var zeroPremise = CityAuthoringCommands.CreateEstablishment(city, linkedB.Snapshot, Establishment(22), "Unlinked Inn", EstablishmentKind.Tavern);
        Assert.That(zeroPremise.Succeeded, Is.True, zeroPremise.Error?.Message);
        Assert.That(zeroPremise.Snapshot!.Establishments, Has.Count.EqualTo(2));
        Assert.That(zeroPremise.Snapshot.OperatesAt, Has.Count.EqualTo(2));
    }

    [Test]
    public void Typed_ids_and_closed_values_are_validated_without_mutating_the_prior_snapshot()
    {
        Assert.That(DistrictId.TryParse("district/00000000-0000-0000-0000-000000000001", out _), Is.True);
        Assert.That(DistrictId.TryParse("district/00000000-0000-0000-0000-00000000000A", out _), Is.False);
        Assert.That(DistrictId.TryParse("use/00000000-0000-0000-0000-000000000001", out _), Is.False);
        Assert.That(DistrictMembershipId.TryParse("membership/00000000-0000-0000-0000-000000000001", out _), Is.True);
        Assert.That(UseId.TryParse("use/00000000-0000-0000-0000-000000000001", out _), Is.True);
        Assert.That(EstablishmentId.TryParse("establishment/00000000-0000-0000-0000-000000000001", out _), Is.True);
        Assert.That(OperatesAtId.TryParse("operates-at/00000000-0000-0000-0000-000000000001", out _), Is.True);
        Assert.That(AuthoringDocumentId.TryParse("11111111-1111-1111-1111-111111111111", out _), Is.True);
        Assert.That(AuthoringDocumentId.TryParse("11111111-1111-1111-1111-11111111111A", out _), Is.False);

        var city = Generate();
        var initial = Empty(city);
        var badDistrict = new AuthoredDistrict(default, "Invalid", Array.Empty<DistrictClassification>());
        var invalidId = AuthoringSnapshot.TryCreate(city, initial.BaseResultSha256, DocumentId,
            new[] { badDistrict }, new[] { new AuthoredDistrictMembership(Membership(30), District(30), "b-0-0") });
        Assert.That(invalidId.Succeeded, Is.False);

        var districtId = District(31);
        var invalidText = CityAuthoringCommands.CreateDistrict(city, initial, districtId, "e\u0301", null, new[]
        {
            new InitialDistrictMembership(Membership(31), "b-0-0")
        });
        Assert.That(invalidText.Succeeded, Is.False, "Decomposed Unicode must be normalized to NFC by the caller.");
        Assert.That(invalidText.Snapshot, Is.SameAs(initial));

        var invalidClassification = CityAuthoringCommands.CreateDistrict(city, initial, districtId, "Valid", new[] { (DistrictClassification)99 }, new[]
        {
            new InitialDistrictMembership(Membership(32), "b-0-0")
        });
        Assert.That(invalidClassification.Succeeded, Is.False);
        Assert.That(invalidClassification.Snapshot, Is.SameAs(initial));
        var controlText = CityAuthoringCommands.CreateDistrict(city, initial, districtId, "East\nWard", null, new[]
        {
            new InitialDistrictMembership(Membership(33), "b-0-0")
        });
        Assert.That(controlText.Succeeded, Is.False);
        Assert.That(controlText.Snapshot, Is.SameAs(initial));
        var tooLongPurpose = CityAuthoringCommands.CreateUse(city, initial, Use(34), "f-0-0-0-0", new string('x', 81));
        Assert.That(tooLongPurpose.Succeeded, Is.False);
        Assert.That(tooLongPurpose.Snapshot, Is.SameAs(initial));
        var tooLongDescription = CityAuthoringCommands.CreateUse(city, initial, Use(35), "f-0-0-0-0", "purpose", new string('x', 2049));
        Assert.That(tooLongDescription.Succeeded, Is.False);
        Assert.That(tooLongDescription.Snapshot, Is.SameAs(initial));
    }

    [Test]
    public void Text_limits_count_unicode_scalars_and_optional_fields_can_be_cleared()
    {
        var city = Generate();
        var initial = Empty(city);
        var maxName = string.Concat(Enumerable.Repeat("😀", 120));
        var accepted = CityAuthoringCommands.CreateDistrict(city, initial, District(35), maxName, null, new[]
        {
            new InitialDistrictMembership(Membership(35), "b-0-0")
        });
        Assert.That(accepted.Succeeded, Is.True, accepted.Error?.Message);
        var tooLong = CityAuthoringCommands.EditDistrict(city, accepted.Snapshot!, District(35), maxName + "x", null);
        Assert.That(tooLong.Succeeded, Is.False);
        Assert.That(tooLong.Snapshot, Is.SameAs(accepted.Snapshot));

        var details = CityAuthoringCommands.SetBuildingDetails(city, accepted.Snapshot!, "f-0-0-0-0", "Hall", "Stone facade");
        Assert.That(details.Succeeded, Is.True, details.Error?.Message);
        var cleared = CityAuthoringCommands.SetBuildingDetails(city, details.Snapshot!, "f-0-0-0-0", string.Empty, string.Empty);
        Assert.That(cleared.Succeeded, Is.True, cleared.Error?.Message);
        Assert.That(cleared.Snapshot!.BuildingDetails, Is.Empty);

        var invalidClear = CityAuthoringCommands.SetBuildingDetails(city, details.Snapshot!, "f-9-9-9-9", null, null);
        Assert.That(invalidClear.Succeeded, Is.False, "A clear command still needs an existing City Building target.");
        Assert.That(invalidClear.Snapshot, Is.SameAs(details.Snapshot));
    }

    [Test]
    public void Every_authored_reference_must_resolve_to_an_existing_city_or_authored_record()
    {
        var city = Generate();
        var initial = Empty(city);

        var unknownBuildingDetails = AuthoringSnapshot.TryCreate(city, initial.BaseResultSha256, DocumentId,
            buildingDetails: new[] { new BuildingDetails("f-9-9-9-9", "Unknown building", null) });
        Assert.That(unknownBuildingDetails.Succeeded, Is.False);

        var unknownUseBuilding = CityAuthoringCommands.CreateUse(city, initial, Use(60), "f-9-9-9-9", "workshop");
        Assert.That(unknownUseBuilding.Succeeded, Is.False);
        Assert.That(unknownUseBuilding.Snapshot, Is.SameAs(initial));

        var establishment = CityAuthoringCommands.CreateEstablishment(city, initial, Establishment(60), "Inn", EstablishmentKind.Tavern);
        Assert.That(establishment.Succeeded, Is.True, establishment.Error?.Message);
        var unknownBuilding = CityAuthoringCommands.LinkEstablishmentToBuilding(city, establishment.Snapshot!, OperatesAt(60), Establishment(60), "f-9-9-9-9");
        Assert.That(unknownBuilding.Succeeded, Is.False);
        Assert.That(unknownBuilding.Snapshot, Is.SameAs(establishment.Snapshot));
        var unknownEstablishment = CityAuthoringCommands.LinkEstablishmentToBuilding(city, establishment.Snapshot!, OperatesAt(61), Establishment(61), "f-0-0-0-0");
        Assert.That(unknownEstablishment.Succeeded, Is.False);
        Assert.That(unknownEstablishment.Snapshot, Is.SameAs(establishment.Snapshot));
    }

    [Test]
    public void Use_and_establishment_edits_and_unlinks_preserve_caller_ids()
    {
        var city = Generate();
        var initial = Empty(city);
        var useId = Use(36);
        var use = CityAuthoringCommands.CreateUse(city, initial, useId, "f-0-0-0-0", "residence", string.Empty);
        Assert.That(use.Succeeded, Is.True, use.Error?.Message);
        Assert.That(use.Snapshot!.Uses.Single().Description, Is.Null);
        var editUse = CityAuthoringCommands.EditUse(city, use.Snapshot, useId, "workshop", "Ground floor");
        Assert.That(editUse.Succeeded, Is.True, editUse.Error?.Message);
        Assert.That(editUse.Snapshot!.Uses.Single().Id, Is.EqualTo(useId));
        Assert.That(editUse.Snapshot.Uses.Single().BuildingId, Is.EqualTo("f-0-0-0-0"));
        Assert.That(editUse.Snapshot.Uses.Single().Purpose, Is.EqualTo("workshop"));
        var removedUse = CityAuthoringCommands.RemoveUse(city, editUse.Snapshot, useId);
        Assert.That(removedUse.Succeeded, Is.True, removedUse.Error?.Message);
        Assert.That(removedUse.Snapshot!.Uses, Is.Empty);

        var establishmentId = Establishment(36);
        var establishment = CityAuthoringCommands.CreateEstablishment(city, removedUse.Snapshot, establishmentId, "Copper Cup", EstablishmentKind.Shop);
        Assert.That(establishment.Succeeded, Is.True, establishment.Error?.Message);
        var editedEstablishment = CityAuthoringCommands.EditEstablishment(city, establishment.Snapshot!, establishmentId, "Copper Cup Inn", EstablishmentKind.Tavern);
        Assert.That(editedEstablishment.Succeeded, Is.True, editedEstablishment.Error?.Message);
        Assert.That(editedEstablishment.Snapshot!.Establishments.Single().Id, Is.EqualTo(establishmentId));
        Assert.That(editedEstablishment.Snapshot.Establishments.Single().Kind, Is.EqualTo(EstablishmentKind.Tavern));

        var relationId = OperatesAt(36);
        var linked = CityAuthoringCommands.LinkEstablishmentToBuilding(city, editedEstablishment.Snapshot, relationId, establishmentId, "f-0-0-0-0");
        Assert.That(linked.Succeeded, Is.True, linked.Error?.Message);
        var unlinked = CityAuthoringCommands.UnlinkEstablishmentFromBuilding(city, linked.Snapshot!, relationId);
        Assert.That(unlinked.Succeeded, Is.True, unlinked.Error?.Message);
        Assert.That(unlinked.Snapshot!.OperatesAt, Is.Empty);
        var relinked = CityAuthoringCommands.LinkEstablishmentToBuilding(city, unlinked.Snapshot, relationId, establishmentId, "f-0-0-0-0");
        Assert.That(relinked.Succeeded, Is.True, relinked.Error?.Message);
        Assert.That(relinked.Snapshot!.OperatesAt.Single().Id, Is.EqualTo(relationId));
    }

    [Test]
    public void Commands_reject_an_identical_but_reopened_City_snapshot_instance()
    {
        var city = Generate(0);
        var current = Empty(city);
        var reopened = Generate(0);
        Assert.That(reopened.DocumentId, Is.EqualTo(city.DocumentId));
        var result = CityAuthoringCommands.CreateDistrict(reopened, current, District(40), "Stale", null, new[]
        {
            new InitialDistrictMembership(Membership(40), "b-0-0")
        });
        Assert.That(result.Succeeded, Is.False);
        Assert.That(result.Error?.Code, Is.EqualTo("city.authoring-stale-pair"));
        Assert.That(result.Snapshot, Is.SameAs(current));
        Assert.That(current.Districts, Is.Empty);
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(21)]
    [TestCase(42)]
    public void Authoring_operations_leave_the_city_v1_document_and_encoded_bytes_unchanged(long seed)
    {
        var city = Generate(seed);
        var before = CityProjectCodec.TryEncode(city);
        Assert.That(before.Succeeded, Is.True, before.Error?.Message);
        var fileName = seed switch
        {
            0 => "seed-0.city.json",
            -1 => "seed-minus-1.city.json",
            21 => "seed-21.city.json",
            42 => "seed-42.city.json",
            _ => throw new ArgumentOutOfRangeException(nameof(seed))
        };
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Golden", fileName);
        Assert.That(File.Exists(path), Is.True);
        Assert.That(before.Bytes, Is.EqualTo(File.ReadAllBytes(path)));
        var snapshot = Empty(city);
        var edited = CityAuthoringCommands.CreateDistrict(city, snapshot, District(50), "Preservation", null, new[]
        {
            new InitialDistrictMembership(Membership(50), city.Blocks[0].Id)
        });
        Assert.That(edited.Succeeded, Is.True, edited.Error?.Message);
        var companion = CityAuthoringCodec.TryEncode(edited.Snapshot);
        Assert.That(companion.Succeeded, Is.True, companion.Error?.Message);
        var reopened = CityAuthoringCodec.TryDecode(companion.Bytes!, city);
        Assert.That(reopened.Succeeded, Is.True, reopened.Error?.Message);
        var after = CityProjectCodec.TryEncode(city);
        Assert.That(after.Succeeded, Is.True, after.Error?.Message);
        Assert.That(after.Bytes, Is.EqualTo(before.Bytes));
        Assert.That(reopened.Snapshot!.BaseSnapshot, Is.SameAs(city));
        Assert.That(reopened.Snapshot.BaseDocumentId, Is.EqualTo(city.DocumentId));
        Assert.That(reopened.Snapshot.BaseResultSha256, Is.EqualTo(before.ResultSha256));
    }
}
