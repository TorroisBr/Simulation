using System.Text;
using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

[TestFixture]
public sealed class CityAuthoringCodecTests
{
    private static readonly AuthoringDocumentId EmptyProfileId = AuthoringDocumentId.FromGuid(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private const string EmptyProfileDigest = "257dab4d27990c2373a040c6b6d9f7f5a3ee6f30f111332e87d52dae6f1aa06e";
    private const string EmptyProfileWithoutDigest = "{\"format\":\"simulation.city.authoring\",\"schemaVersion\":1,\"baseFormat\":\"simulation.city.project\",\"baseSchemaVersion\":1,\"baseDocumentId\":\"city.orthogonal-grid/v1/0\",\"baseResultSha256\":\"10f2b37432177806fc9b44b7bb27d0ef5e0b888a49b5ecf8486f64f98b61ce62\",\"authoringDocumentId\":\"11111111-1111-1111-1111-111111111111\",\"authored\":{\"districts\":[],\"districtMemberships\":[],\"buildingDetails\":[],\"uses\":[],\"establishments\":[],\"operatesAt\":[]}}";
    // Independent schema vector: the fixed digest is over these UTF-8 bytes, without a trailing newline.
    private const string UnicodeProfileDigest = "a760b7110bffea58a560104a1fa1732128d9e56f6a06b8a9e5f7fc7bc5005149";
    private const string UnicodeProfileWithoutDigest = "{\"format\":\"simulation.city.authoring\",\"schemaVersion\":1,\"baseFormat\":\"simulation.city.project\",\"baseSchemaVersion\":1,\"baseDocumentId\":\"city.orthogonal-grid/v1/0\",\"baseResultSha256\":\"10f2b37432177806fc9b44b7bb27d0ef5e0b888a49b5ecf8486f64f98b61ce62\",\"authoringDocumentId\":\"11111111-1111-1111-1111-111111111111\",\"authored\":{\"districts\":[{\"id\":\"district/00000000-0000-0000-0000-000000000001\",\"name\":\"Ward\u3000\U0002000B\\\"\\\\Path\",\"classifications\":[]}],\"districtMemberships\":[{\"id\":\"membership/00000000-0000-0000-0000-000000000002\",\"districtId\":\"district/00000000-0000-0000-0000-000000000001\",\"blockId\":\"b-0-0\"}],\"buildingDetails\":[],\"uses\":[],\"establishments\":[],\"operatesAt\":[]}}";

    private static CityDocument Generate(long seed = 0) => CityGenerator.TryGenerate(seed).Document!;

    private static AuthoringSnapshot Empty(CityDocument city, AuthoringDocumentId? id = null)
    {
        var encoded = CityAuthoringCodec.TryCreateEmpty(city, id ?? EmptyProfileId);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        return encoded.Snapshot!;
    }

    [Test]
    public void Empty_profile_matches_the_canonical_bytes_and_sha256_vector()
    {
        var city = Generate(0);
        var encoded = CityAuthoringCodec.TryEncode(Empty(city));
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        Assert.That(encoded.AuthoringSha256, Is.EqualTo(EmptyProfileDigest));
        var expected = EmptyProfileWithoutDigest[..^1] + ",\"authoringSha256\":\"" + EmptyProfileDigest + "\"}\n";
        Assert.That(encoded.Bytes, Is.EqualTo(Encoding.UTF8.GetBytes(expected)));
        Assert.That(encoded.Bytes![^1], Is.EqualTo((byte)'\n'));
        Assert.That(encoded.Bytes!.Take(3).ToArray(), Is.Not.EqualTo(new byte[] { 0xef, 0xbb, 0xbf }));

        var decoded = CityAuthoringCodec.TryDecode(encoded.Bytes, city);
        Assert.That(decoded.Succeeded, Is.True, decoded.Error?.Message);
        Assert.That(decoded.AuthoringSha256, Is.EqualTo(EmptyProfileDigest));
        Assert.That(decoded.Snapshot!.BaseSnapshot, Is.SameAs(city));
        Assert.That(CityAuthoringCodec.TryEncode(decoded.Snapshot).Bytes, Is.EqualTo(encoded.Bytes));
    }

    [Test]
    public void Nonempty_unicode_profile_matches_independent_canonical_bytes_and_digest_vector()
    {
        var city = Generate(0);
        var name = "Ward\u3000\U0002000B\"\\Path";
        var created = CityAuthoringCommands.CreateDistrict(city, Empty(city),
            DistrictId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000001")), name, null, new[]
            {
                new InitialDistrictMembership(
                    DistrictMembershipId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000002")), "b-0-0")
            });
        Assert.That(created.Succeeded, Is.True, created.Error?.Message);

        var encoded = CityAuthoringCodec.TryEncode(created.Snapshot);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        Assert.That(encoded.AuthoringSha256, Is.EqualTo(UnicodeProfileDigest));
        var expected = UnicodeProfileWithoutDigest[..^1] + ",\"authoringSha256\":\"" + UnicodeProfileDigest + "\"}\n";
        Assert.That(encoded.Bytes, Is.EqualTo(Encoding.UTF8.GetBytes(expected)));

        var decoded = CityAuthoringCodec.TryDecode(encoded.Bytes!, city);
        Assert.That(decoded.Succeeded, Is.True, decoded.Error?.Message);
        Assert.That(decoded.Snapshot!.Districts.Single().Name, Is.EqualTo(name));
    }

    [Test]
    public void Nonempty_profile_encodes_records_and_classifications_in_canonical_order()
    {
        var city = Generate();
        var snapshot = Empty(city);
        var created = CityAuthoringCommands.CreateDistrict(city, snapshot,
            DistrictId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000001")), "Ward",
            new[]
            {
                DistrictClassification.Residential, DistrictClassification.Commercial, DistrictClassification.Industrial,
                DistrictClassification.Artisan, DistrictClassification.Administrative
            }, new[]
            {
                new InitialDistrictMembership(DistrictMembershipId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000002")), "b-0-1"),
                new InitialDistrictMembership(DistrictMembershipId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000003")), "b-0-0")
            });
        Assert.That(created.Succeeded, Is.True, created.Error?.Message);
        var encoded = CityAuthoringCodec.TryEncode(created.Snapshot);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var text = Encoding.UTF8.GetString(encoded.Bytes!);
        Assert.That(text, Does.Contain("\"classifications\":[\"administrative\",\"artisan\",\"commercial\",\"industrial\",\"residential\"]"));
        Assert.That(text.IndexOf("membership/00000000-0000-0000-0000-000000000002", StringComparison.Ordinal),
            Is.LessThan(text.IndexOf("membership/00000000-0000-0000-0000-000000000003", StringComparison.Ordinal)));
        var decoded = CityAuthoringCodec.TryDecode(encoded.Bytes!, city);
        Assert.That(decoded.Succeeded, Is.True, decoded.Error?.Message);
        Assert.That(decoded.Snapshot!.Districts.Single().Classifications,
            Is.EqualTo(new[]
            {
                DistrictClassification.Administrative, DistrictClassification.Artisan, DistrictClassification.Commercial,
                DistrictClassification.Industrial, DistrictClassification.Residential
            }));
    }

    [Test]
    public void Every_record_shape_round_trips_with_optional_values_and_raw_utf8()
    {
        var city = Generate();
        var snapshot = Empty(city);
        var districtId = DistrictId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000031"));
        var membershipId = DistrictMembershipId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000032"));
        var created = CityAuthoringCommands.CreateDistrict(city, snapshot, districtId, "Café", new[] { DistrictClassification.Commercial }, new[]
        {
            new InitialDistrictMembership(membershipId, "b-0-0")
        });
        Assert.That(created.Succeeded, Is.True, created.Error?.Message);
        var details = CityAuthoringCommands.SetBuildingDetails(city, created.Snapshot!, "f-0-0-0-0", "Café", "Stone");
        Assert.That(details.Succeeded, Is.True, details.Error?.Message);
        var useA = CityAuthoringCommands.CreateUse(city, details.Snapshot!, UseId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000033")), "f-0-0-0-0", "shop", "Ground floor");
        Assert.That(useA.Succeeded, Is.True, useA.Error?.Message);
        var useB = CityAuthoringCommands.CreateUse(city, useA.Snapshot!, UseId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000034")), "f-0-0-0-0", "dwelling");
        Assert.That(useB.Succeeded, Is.True, useB.Error?.Message);
        var establishmentId = EstablishmentId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000035"));
        var establishment = CityAuthoringCommands.CreateEstablishment(city, useB.Snapshot!, establishmentId, "The Lantern", EstablishmentKind.Tavern, "Evening meals");
        Assert.That(establishment.Succeeded, Is.True, establishment.Error?.Message);
        var linked = CityAuthoringCommands.LinkEstablishmentToBuilding(city, establishment.Snapshot!,
            OperatesAtId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000036")), establishmentId, "f-0-0-0-0");
        Assert.That(linked.Succeeded, Is.True, linked.Error?.Message);

        var encoded = CityAuthoringCodec.TryEncode(linked.Snapshot);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var text = Encoding.UTF8.GetString(encoded.Bytes!);
        Assert.That(text, Does.Contain("Café"));
        Assert.That(text, Does.Not.Contain("Caf\\u00e9"));
        Assert.That(text, Does.Contain("\"description\":\"Ground floor\""));
        var decoded = CityAuthoringCodec.TryDecode(encoded.Bytes!, city);
        Assert.That(decoded.Succeeded, Is.True, decoded.Error?.Message);
        Assert.That(decoded.Snapshot!.Districts.Single().Name, Is.EqualTo("Café"));
        Assert.That(decoded.Snapshot.DistrictMemberships.Single().BlockId, Is.EqualTo("b-0-0"));
        Assert.That(decoded.Snapshot.BuildingDetails.Single().Name, Is.EqualTo("Café"));
        Assert.That(decoded.Snapshot.Uses, Has.Count.EqualTo(2));
        Assert.That(decoded.Snapshot.Uses.Single(item => item.Id == useB.Snapshot!.Uses.Last().Id).Description, Is.Null);
        Assert.That(decoded.Snapshot.Establishments.Single().Kind, Is.EqualTo(EstablishmentKind.Tavern));
        Assert.That(decoded.Snapshot.OperatesAt.Single().BuildingId, Is.EqualTo("f-0-0-0-0"));
    }

    [Test]
    public void Decode_rejects_tampering_duplicate_keys_unknown_fields_and_noncanonical_bytes()
    {
        var city = Generate();
        var encoded = CityAuthoringCodec.TryEncode(Empty(city));
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var text = Encoding.UTF8.GetString(encoded.Bytes!);

        var changedAuthoringId = text.Replace("11111111-1111-1111-1111-111111111111", "22222222-2222-2222-2222-222222222222", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(changedAuthoringId), city).Error?.Code,
            Is.EqualTo("city.authoring-digest-mismatch"));

        var duplicate = text.Replace("\"format\":\"simulation.city.authoring\"", "\"format\":\"simulation.city.authoring\",\"format\":\"simulation.city.authoring\"", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(duplicate), city).Error?.Code,
            Is.EqualTo("city.authoring-invalid-json"));

        var unknown = text.Replace("\"authoringSha256\":", "\"unexpected\":0,\"authoringSha256\":", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(unknown), city).Error?.Code,
            Is.EqualTo("city.authoring-invalid-document"));

        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(" " + text), city).Error?.Code,
            Is.EqualTo("city.authoring-noncanonical"));
        Assert.That(CityAuthoringCodec.TryDecode(new byte[] { 0xc3, 0x28 }, city).Error?.Code,
            Is.EqualTo("city.authoring-invalid-json"));
        Assert.That(CityAuthoringCodec.TryDecode(new byte[CityAuthoringCodec.MaximumFileBytes + 1], city).Error?.Code,
            Is.EqualTo("city.authoring-file-too-large"));

        var otherBase = Generate(-1);
        Assert.That(CityAuthoringCodec.TryDecode(encoded.Bytes!, otherBase).Error?.Code,
            Is.EqualTo("city.authoring-base-mismatch"));
        var tooDeep = CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes("[[[[[[[[[0]]]]]]]]]"), city);
        Assert.That(tooDeep.Error?.Code, Is.EqualTo("city.authoring-invalid-json"));
    }

    [Test]
    public void Decoder_rejects_escaped_unpaired_surrogates_in_property_names_and_string_values()
    {
        var city = Generate();
        var encoded = CityAuthoringCodec.TryEncode(Empty(city));
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var text = Encoding.UTF8.GetString(encoded.Bytes!);

        var invalidPropertyName = text.Replace("\"format\"", "\"\\ud800\"", StringComparison.Ordinal);
        var propertyResult = CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(invalidPropertyName), city);
        Assert.That(propertyResult.Succeeded, Is.False);
        Assert.That(propertyResult.Snapshot, Is.Null);
        Assert.That(propertyResult.Error?.Code, Is.EqualTo("city.authoring-invalid-json"));

        var invalidStringValue = text.Replace("\"format\":\"simulation.city.authoring\"",
            "\"format\":\"\\udc00\"", StringComparison.Ordinal);
        var valueResult = CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(invalidStringValue), city);
        Assert.That(valueResult.Succeeded, Is.False);
        Assert.That(valueResult.Snapshot, Is.Null);
        Assert.That(valueResult.Error?.Code, Is.EqualTo("city.authoring-invalid-json"));
    }

    [Test]
    public void Digest_binds_authored_records_and_base_identity_and_digest()
    {
        var city = Generate();
        var created = CityAuthoringCommands.CreateDistrict(city, Empty(city),
            DistrictId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000041")), "Old Ward", null, new[]
            {
                new InitialDistrictMembership(DistrictMembershipId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000042")), "b-0-0")
            });
        Assert.That(created.Succeeded, Is.True, created.Error?.Message);
        var encoded = CityAuthoringCodec.TryEncode(created.Snapshot);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var text = Encoding.UTF8.GetString(encoded.Bytes!);

        var changedRecord = text.Replace("\"name\":\"Old Ward\"", "\"name\":\"New Ward\"", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(changedRecord), city).Error?.Code,
            Is.EqualTo("city.authoring-digest-mismatch"));
        var changedBaseId = text.Replace("city.orthogonal-grid/v1/0", "city.orthogonal-grid/v1/1", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(changedBaseId), city).Error?.Code,
            Is.EqualTo("city.authoring-base-mismatch"));
        var baseDigest = created.Snapshot!.BaseResultSha256;
        var replacementBaseDigest = baseDigest == new string('0', 64) ? new string('1', 64) : new string('0', 64);
        var changedBaseDigest = text.Replace(baseDigest, replacementBaseDigest, StringComparison.Ordinal);
        Assert.That(changedBaseDigest, Is.Not.EqualTo(text), "The tamper fixture must change the encoded base digest.");
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(changedBaseDigest), city).Error?.Code,
            Is.EqualTo("city.authoring-base-mismatch"));
    }

    [Test]
    public void Decoder_rejects_null_optional_values_and_unknown_schema_versions()
    {
        var city = Generate();
        var snapshot = Empty(city);
        var use = CityAuthoringCommands.CreateUse(city, snapshot,
            UseId.FromGuid(Guid.Parse("00000000-0000-0000-0000-000000000011")), "f-0-0-0-0", "workshop");
        Assert.That(use.Succeeded, Is.True, use.Error?.Message);
        var encoded = CityAuthoringCodec.TryEncode(use.Snapshot);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        var text = Encoding.UTF8.GetString(encoded.Bytes!);
        var nullDescription = text.Replace("\"purpose\":\"workshop\"", "\"purpose\":\"workshop\",\"description\":null", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(nullDescription), city).Error?.Code,
            Is.EqualTo("city.authoring-invalid-document"));
        var unsupported = text.Replace("\"schemaVersion\":1", "\"schemaVersion\":2", StringComparison.Ordinal);
        Assert.That(CityAuthoringCodec.TryDecode(Encoding.UTF8.GetBytes(unsupported), city).Error?.Code,
            Is.EqualTo("city.authoring-unsupported-schema"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(21)]
    [TestCase(42)]
    public void Companion_pairing_uses_existing_city_v1_bytes_for_design_seed_vectors(long seed)
    {
        var city = Generate(seed);
        var cityBefore = CityProjectCodec.TryEncode(city);
        Assert.That(cityBefore.Succeeded, Is.True, cityBefore.Error?.Message);
        var companion = CityAuthoringCodec.TryEncode(Empty(city));
        Assert.That(companion.Succeeded, Is.True, companion.Error?.Message);
        var reopened = CityAuthoringCodec.TryDecode(companion.Bytes!, city);
        Assert.That(reopened.Succeeded, Is.True, reopened.Error?.Message);
        var cityAfter = CityProjectCodec.TryEncode(city);
        Assert.That(cityAfter.Bytes, Is.EqualTo(cityBefore.Bytes));
        Assert.That(cityAfter.ResultSha256, Is.EqualTo(cityBefore.ResultSha256));
    }
}
