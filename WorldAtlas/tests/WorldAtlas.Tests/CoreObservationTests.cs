using System.Security.Cryptography;
using System.Text;
using WorldAtlas.Observations.Comparison;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Parsing;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class CoreObservationTests
{
    private readonly ObservationFileReader _reader = new();
    private readonly ObservationComparer _comparer = new();

    [Test]
    public void ReadsClosedCoreProfileAndPreservesTypedSourceRevisions()
    {
        var bytes = CoreObservationFixture.Create();
        var observation = _reader.Read(bytes);

        Assert.That(observation.SourceKind, Is.EqualTo(ObservationSourceKind.Core));
        Assert.That(observation.Profile, Is.EqualTo("atlas.daily-map-stock/v1"));
        Assert.That(observation.WorldId, Is.EqualTo(CoreObservationFixture.WorldId));
        Assert.That(observation.RawDigest,
            Is.EqualTo(Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));
        Assert.That(observation.Geography.SourceStamp!.GetRevision("spatialRevision"), Is.EqualTo("1"));
        Assert.That(observation.Cities.SourceStamp!.GetRevision("identityIndexRevision"), Is.EqualTo("1"));
        Assert.That(observation.Cities.SourceStamp.GetRevision("anchorRevision"), Is.EqualTo("0"));
        Assert.That(observation.CityMarketStock.SourceStamp!.GetRevision("marketRevision"), Is.EqualTo("1"));
        Assert.That(observation.Cities.Rows.Single().P8LocationId, Is.Null);
        Assert.That(observation.TryGetStock("city-1", "TRIGO", out var row), Is.True);
        Assert.That(row!.Quantity, Is.EqualTo(20));
    }

    [Test]
    public void KeepsDemoAndCoreProfilesSeparateAndRejectsInvalidCoreIdentityAndProducer()
    {
        var demo = ObservationFixture.Read("observation-day-1.json");
        var core = _reader.Read(CoreObservationFixture.Create());
        var mixed = _comparer.Compare(demo, core);

        Assert.That(mixed.IsComparable, Is.False);
        Assert.That(mixed.Summary, Does.Contain("different source kinds or profiles"));
        AssertCode(CoreObservationFixture.Create(profile: "atlas.future/v1"), "unsupported-profile");
        AssertCode(CoreObservationFixture.Create(sourceKind: "demo"), "invalid-source-kind");
        AssertCode(CoreObservationFixture.Create(worldId: "world:00000000000000000000000000000000"), "invalid-core-identity");
        AssertCode(CoreObservationFixture.Create(runId: "run:AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA"), "invalid-core-identity");
        AssertCode(CoreObservationFixture.Create(producerId: "other.producer"), "unsupported-core-producer");
        AssertCode(CoreObservationFixture.Create(build: "not-a-sha256"), "unsupported-core-producer");
    }

    [Test]
    public void EnforcesCoreSourceStampRevisionAndScalarStringRules()
    {
        var json = Encoding.UTF8.GetString(CoreObservationFixture.Create());

        AssertCode(Encoding.UTF8.GetBytes(json.Replace("\"spatialRevision\":\"1\"", "\"spatialRevision\":\"01\"", StringComparison.Ordinal)),
            "invalid-decimal-string");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("\"spatialRevision\":\"1\"", "\"spatialRevision\":\"-1\"", StringComparison.Ordinal)),
            "invalid-decimal-string");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("\"spatialRevision\":\"1\"", "\"spatialRevision\":\"9223372036854775808\"", StringComparison.Ordinal)),
            "invalid-decimal-string");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("Field Town", "Field\\u0009Town", StringComparison.Ordinal)),
            "control-character");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("Field Town", "Field\\uD800", StringComparison.Ordinal)),
            "invalid-unicode-scalar");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("\"coverage\":\"complete\"", "\"coverage\":\"unsupported\"", StringComparison.Ordinal)),
            "invalid-geography-scope");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("\"q\":0", "\"q\":-0", StringComparison.Ordinal)),
            "invalid-integer");
        AssertCode(Encoding.UTF8.GetBytes(json.Replace("\"quantity\":20", "\"quantity\":2147483648", StringComparison.Ordinal)),
            "invalid-core-stock-quantity");
        AssertCode(CoreObservationFixture.Create(day: 0), "invalid-completed-boundary");
    }

    [Test]
    public void PreservesTerrainRevisionAsAnExactIdentityToken()
    {
        const string terrainRevision = "p8-terrain:rev-A/alpha";
        var observation = _reader.Read(CoreObservationFixture.Create(terrainRevision: terrainRevision));

        Assert.That(observation.Geography.Hexes.Single().TerrainRevision, Is.EqualTo(terrainRevision));
        AssertCode(CoreObservationFixture.Create(terrainRevision: "   "), "blank-identity");
    }

    [Test]
    public void RejectsPathLikeCoreIdentityFieldsAndAcceptsAuthoredNamespaceTokens()
    {
        const string authoredToken = "hex/terrain:marsh-v1";
        var observation = _reader.Read(CoreObservationFixture.Create(terrainRevision: authoredToken));

        Assert.That(observation.Geography.Hexes.Single().TerrainRevision, Is.EqualTo(authoredToken));
        AssertCode(CoreObservationFixture.Create(terrainRevision: @"C:\private\terrain.json"), "invalid-core-identity");
        AssertCode(CoreObservationFixture.Create(terrainRevision: "/private/terrain.json"), "invalid-core-identity");
        AssertCode(CoreObservationFixture.Create(cityId: "../private-city"), "invalid-core-identity");
    }

    [Test]
    public void ComparesAdjacentCoreCutsAndReportsObservedDifferenceWithBothRevisions()
    {
        var (before, after) = CoreObservationFixture.ReadPair(
            beforeQuantity: 450, afterQuantity: 480, beforeMarketRevision: "4", afterMarketRevision: "5");
        var result = _comparer.Compare(before, after);

        Assert.That(result.IsComparable, Is.True);
        Assert.That(result.BeforeBoundary, Is.EqualTo(new ObservationBoundary(1, 1)));
        Assert.That(result.AfterBoundary, Is.EqualTo(new ObservationBoundary(2, 2)));
        Assert.That(result.ScopeDescription, Is.EqualTo("City city-1 · item TRIGO"));
        Assert.That(result.Differences, Has.Length.EqualTo(1));
        Assert.That(result.Differences[0].Before.Value, Is.EqualTo(450L));
        Assert.That(result.Differences[0].After.Value, Is.EqualTo(480L));
        Assert.That(result.Summary, Does.Contain("Observed difference"));
        Assert.That(result.Summary, Does.Contain("Day 1, sequence 1 → Day 2, sequence 2"));
        Assert.That(result.Summary, Does.Contain("Market revision 4 → 5"));
        Assert.That(result.Summary, Does.Contain("causal events are not covered"));
    }

    [Test]
    public void DoesNotInferNumericDeltaWhenCoreStockRowAppearsOrDisappears()
    {
        var beforeBytes = CoreObservationFixture.Create(quantity: 0);
        var before = _reader.Read(beforeBytes);
        var after = _reader.Read(CoreObservationFixture.Create(index: 1, previousDigest: before.RawDigest,
            day: 2, sequence: 2, includeStockRow: false, marketRevision: "2"));
        var result = _comparer.Compare(before, after);

        Assert.That(result.IsComparable, Is.True);
        Assert.That(result.Differences, Has.Length.EqualTo(1));
        Assert.That(result.Differences[0].Before.Availability, Is.EqualTo(FactAvailability.Known));
        Assert.That(result.Differences[0].After.Availability, Is.EqualTo(FactAvailability.Unknown));
        Assert.That(result.Summary, Does.Contain("row presence changed from present to absent"));
        Assert.That(result.Summary, Does.Contain("no numeric delta was inferred"));
    }

    [Test]
    public void RejectsCoreComparisonsAcrossRunsProducersScopesGapsAndUnlinkedBytes()
    {
        var (before, after) = CoreObservationFixture.ReadPair();
        AssertRejected(before, after with { WorldId = "world:33333333333333333333333333333333" }, "different worlds or runs");
        AssertRejected(before, after with { RunId = "run:33333333333333333333333333333333" }, "different worlds or runs");
        AssertRejected(before, after with { Producer = after.Producer with { Build = new string('c', 64) } }, "different schema or producer");
        AssertRejected(before, after with { CityMarketStock = after.CityMarketStock with { Scope = new StockScope("city-2", "TRIGO") } },
            "different named capability scopes");
        AssertRejected(before, after with { ObservationIndex = 2 }, "not adjacent");
        AssertRejected(before, after with { PreviousDigest = new string('0', 64) }, "exact bytes");
        AssertRejected(before, after with { Boundary = new ObservationBoundary(1, 2) }, "strictly increasing");
    }

    [Test]
    public async Task ReadsTheOfficialProtectedProducerPairWhenConfigured()
    {
        var directory = Environment.GetEnvironmentVariable("WORLD_ATLAS_LAB_OBSERVATION_PAIR_DIRECTORY");
        if (string.IsNullOrWhiteSpace(directory))
        {
            Assert.Ignore("Set WORLD_ATLAS_LAB_OBSERVATION_PAIR_DIRECTORY to run the real LAB-OBS-A conformance check.");
        }

        var expectedFirst = Environment.GetEnvironmentVariable("WORLD_ATLAS_LAB_OBSERVATION_SHA256_0");
        var expectedSecond = Environment.GetEnvironmentVariable("WORLD_ATLAS_LAB_OBSERVATION_SHA256_1");
        Assert.That(expectedFirst, Does.Match("^[0-9a-f]{64}$"));
        Assert.That(expectedSecond, Does.Match("^[0-9a-f]{64}$"));
        var files = Directory.EnumerateFiles(directory!, "*.atlas-observation.json")
            .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
        Assert.That(files, Has.Length.EqualTo(2));

        var before = await _reader.ReadFileAsync(files[0]);
        var after = await _reader.ReadFileAsync(files[1]);
        Assert.That(before.RawDigest, Is.EqualTo(expectedFirst));
        Assert.That(after.RawDigest, Is.EqualTo(expectedSecond));
        Assert.That(before.SourceKind, Is.EqualTo(ObservationSourceKind.Core));
        Assert.That(after.SourceKind, Is.EqualTo(ObservationSourceKind.Core));
        Assert.That(before.ObservationIndex, Is.EqualTo(0));
        Assert.That(after.ObservationIndex, Is.EqualTo(1));
        Assert.That(after.PreviousDigest, Is.EqualTo(before.RawDigest));
        Assert.That(after.Boundary.AbsoluteDay, Is.GreaterThan(before.Boundary.AbsoluteDay));
        Assert.That(after.Boundary.CompletedSequence, Is.GreaterThan(before.Boundary.CompletedSequence));
        Assert.That(before.TryGetStock(before.CityMarketStock.Scope.CityId,
            before.CityMarketStock.Scope.ItemDefinitionId, out var beforeRow), Is.True);
        Assert.That(after.TryGetStock(after.CityMarketStock.Scope.CityId,
            after.CityMarketStock.Scope.ItemDefinitionId, out var afterRow), Is.True);
        Assert.That(afterRow!.Quantity, Is.Not.EqualTo(beforeRow!.Quantity));
        Assert.That(_comparer.Compare(before, after).IsComparable, Is.True);
    }

    private void AssertCode(byte[] bytes, string code)
    {
        var exception = Assert.Throws<ObservationValidationException>(() => _reader.Read(bytes));
        Assert.That(exception!.Code, Is.EqualTo(code));
    }

    private void AssertRejected(ObservationDocument before, ObservationDocument after, string message)
    {
        var result = _comparer.Compare(before, after);
        Assert.That(result.IsComparable, Is.False);
        Assert.That(result.Summary, Does.Contain(message));
        Assert.That(result.Differences, Is.Empty);
    }
}
