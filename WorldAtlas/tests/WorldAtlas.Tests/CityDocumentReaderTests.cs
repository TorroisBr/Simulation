using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Encodings.Web;
using City.Core;
using WorldAtlas.Desktop.City;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class CityDocumentReaderTests
{
    private static string FixtureDirectory =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "city");

    [TestCase("seed-0.city.json", "city.orthogonal-grid/v1/0")]
    [TestCase("seed-minus-1.city.json", "city.orthogonal-grid/v1/-1")]
    [TestCase("seed-max.city.json", "city.orthogonal-grid/v1/9223372036854775807")]
    [TestCase("seed-min.city.json", "city.orthogonal-grid/v1/-9223372036854775808")]
    public void GoldenDocumentsDecodeThroughThePinnedCityCodecAndKeepRawFingerprint(string fileName, string documentId)
    {
        var path = Path.Combine(FixtureDirectory, fileName);
        var bytes = File.ReadAllBytes(path);
        var before = SHA256.HashData(bytes);
        using var json = JsonDocument.Parse(bytes);
        var expectedResultDigest = json.RootElement.GetProperty("resultSha256").GetString();

        var snapshot = new CityDocumentReader().ReadBytes(bytes);

        Assert.That(snapshot.Document.DocumentId, Is.EqualTo(documentId));
        Assert.That(snapshot.ResultSha256, Is.EqualTo(expectedResultDigest));
        Assert.That(snapshot.InputSha256, Is.EqualTo(Convert.ToHexString(before).ToLowerInvariant()));
        Assert.That(snapshot.Document.Intersections, Has.Count.EqualTo(9));
        Assert.That(snapshot.Document.Streets, Has.Count.EqualTo(12));
        Assert.That(snapshot.Document.Blocks, Has.Count.EqualTo(4));
        Assert.That(snapshot.Document.Lots, Has.Count.EqualTo(16));
        Assert.That(snapshot.Document.Buildings, Has.Count.EqualTo(16));
        Assert.That(snapshot.SceneShapes, Has.Count.EqualTo(57));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(bytes));
        Assert.That(SHA256.HashData(File.ReadAllBytes(path)), Is.EqualTo(before));
    }

    [Test]
    public void SeedZeroProjectsExactStreetFacesBoundsAndCanonicalFootprint()
    {
        var bytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, "seed-0.city.json"));
        var snapshot = new CityDocumentReader().ReadBytes(bytes);

        Assert.That(snapshot.MapBounds, Is.EqualTo(new CityRect(0, 0, 15_400, 13_400)));
        Assert.That(snapshot.SceneShapes.Single(shape => shape.Kind == CityElementKind.Street && shape.Id == "h-0-0").Bounds,
            Is.EqualTo(new CityRect(800, 0, 7_800, 800)));
        Assert.That(snapshot.SceneShapes.Single(shape => shape.Kind == CityElementKind.Street && shape.Id == "v-0-0").Bounds,
            Is.EqualTo(new CityRect(0, 800, 800, 5_800)));
        Assert.That(snapshot.SceneShapes.Single(shape => shape.Kind == CityElementKind.Building && shape.Id == "f-0-0-0-0").Bounds,
            Is.EqualTo(new CityRect(1_744, 1_572, 3_844, 2_772)));
    }

    [Test]
    public void SelectionListAndInspectorUseSnapshotTypedIdsAndExistingReferences()
    {
        var snapshot = new CityDocumentReader().ReadBytes(
            File.ReadAllBytes(Path.Combine(FixtureDirectory, "seed-0.city.json")));
        var expectedKinds = new[]
        {
            CityElementKind.Building,
            CityElementKind.Lot,
            CityElementKind.Block,
            CityElementKind.Street,
            CityElementKind.Intersection
        };

        Assert.That(snapshot.SelectionItems.Select(item => item.Key.Kind).Distinct(), Is.EqualTo(expectedKinds));
        Assert.That(snapshot.SelectionItems.Where(item => item.Key.Kind == CityElementKind.Building)
            .Select(item => item.Key.Id), Is.Ordered.Using<string>(StringComparer.Ordinal));

        var building = snapshot.SelectionItems.Single(item => item.Key.Kind == CityElementKind.Building && item.Key.Id == "f-0-0-0-0");
        var facts = snapshot.BuildInspectorFacts(building.Key);
        Assert.That(facts.Single(fact => fact.Name == "Document").Value, Is.EqualTo("city.orthogonal-grid/v1/0"));
        Assert.That(facts.Single(fact => fact.Name == "Recorded generator").Value, Is.EqualTo("city.orthogonal-grid v1"));
        Assert.That(facts.Single(fact => fact.Name == "Input file SHA-256").Value, Is.EqualTo(snapshot.InputSha256));
        Assert.That(facts.Single(fact => fact.Name == "Lot").Value, Is.EqualTo("l-0-0-0-0"));

        var street = snapshot.SelectionItems.Single(item => item.Key.Kind == CityElementKind.Street && item.Key.Id == "h-0-0");
        var streetFacts = snapshot.BuildInspectorFacts(street.Key);
        Assert.That(streetFacts.Single(fact => fact.Name == "Graph segment").Value, Is.EqualTo("7800 cm"));
        Assert.That(streetFacts.Single(fact => fact.Name == "Rendered street surface").Value,
            Is.EqualTo("7000 × 800 cm (axis span 7000 cm)"));
        Assert.That(streetFacts.Single(fact => fact.Name == "From intersection").Value, Is.EqualTo("n-0-0"));
    }

    [Test]
    public void ClosedSurfacePickingUsesBuildingLotBlockStreetIntersectionPriorityAndOrdinalTieBreaks()
    {
        var snapshot = new CityDocumentReader().ReadBytes(
            File.ReadAllBytes(Path.Combine(FixtureDirectory, "seed-0.city.json")));

        Assert.That(snapshot.Pick(2_794, 2_172), Is.EqualTo(new CityElementKey(
            snapshot.Identity, CityElementKind.Building, "f-0-0-0-0")));
        Assert.That(snapshot.Pick(4_300, 2_000), Is.EqualTo(new CityElementKey(
            snapshot.Identity, CityElementKind.Lot, "l-0-0-0-0")));
        Assert.That(snapshot.Pick(800, 400), Is.EqualTo(new CityElementKey(
            snapshot.Identity, CityElementKind.Street, "h-0-0")));
        Assert.That(snapshot.Pick(double.NaN, 0), Is.Null);
    }

    [Test]
    public void PathBoundaryAcceptsOnlyLocalCitySuffixAndRejectsInvalidUtf8WithoutFallback()
    {
        Assert.That(CityDocumentReader.SupportsPath("C:\\temp\\seed.city.json"), Is.True);
        Assert.That(CityDocumentReader.SupportsPath("seed.CITY.JSON"), Is.True);
        Assert.That(CityDocumentReader.SupportsPath("seed.json"), Is.False);
        Assert.That(CityDocumentReader.SupportsPath(""), Is.False);
        Assert.That(async () => await new CityDocumentReader().ReadFileAsync("unsupported.json"),
            Throws.TypeOf<CityViewerOpenException>().With.Property(nameof(CityViewerOpenException.Code)).EqualTo("city.path-unsupported"));
        Assert.That(() => new CityDocumentReader().ReadBytes([0xff]),
            Throws.TypeOf<CityViewerOpenException>().With.Property(nameof(CityViewerOpenException.Code)).EqualTo("city.invalid-json"));
    }

    [Test]
    public void ReaderSurfacesPinnedCodecDiagnosticsForUnsupportedFormatSchemaDigestDuplicatesAndNoncanonicalBytes()
    {
        var bytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, "seed-0.city.json"));

        AssertRejected(Rewrite(bytes, root => root["format"] = "simulation.city.other", rehashCity: false), "city.unsupported-schema");
        AssertRejected(Rewrite(bytes, root => root["schemaVersion"] = 2, rehashCity: false), "city.unsupported-schema");
        AssertRejected(Rewrite(bytes, root => root["resultSha256"] = new string('0', 64), rehashCity: false), "city.digest-mismatch");

        var canonicalText = Encoding.UTF8.GetString(bytes).TrimEnd('\r', '\n');
        var duplicated = Encoding.UTF8.GetBytes(canonicalText[..^1] + ",\"format\":\"simulation.city.project\"}\n");
        AssertRejected(duplicated, "city.invalid-json");

        var noncanonical = JsonNode.Parse(bytes)!.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }) + "\n";
        AssertRejected(Encoding.UTF8.GetBytes(noncanonical), "city.noncanonical");
    }

    [Test]
    public void ReaderRejectsCorrectlyRehashedInvalidDiscreteGeometryWithCodecDiagnostic()
    {
        var bytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, "seed-0.city.json"));
        var invalidGeometry = Rewrite(bytes, root =>
        {
            var intersections = root["city"]!["intersections"]!.AsArray();
            intersections[0]!["x"] = 401;
        }, rehashCity: true);

        AssertRejected(invalidGeometry, "city.invalid-geometry");
    }

    [Test]
    public void BoundedSnapshotRejectsOversizeGrowthMutationAndCancellation()
    {
        var oversized = new MemoryStream(new byte[CityContract.MaximumFileBytes + 1]);
        Assert.That(async () => await CityDocumentReader.ReadStableSnapshotAsync(
                oversized, oversized.Length, () => oversized.Length),
            Throws.TypeOf<CityViewerOpenException>().With.Property(nameof(CityViewerOpenException.Code)).EqualTo("city.file-too-large"));

        var changing = new MemoryStream([1, 2, 3]);
        Assert.That(async () => await CityDocumentReader.ReadStableSnapshotAsync(changing, 3, () => 4),
            Throws.TypeOf<CityViewerOpenException>().With.Property(nameof(CityViewerOpenException.Code)).EqualTo("city.file-changed"));

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var cancelled = new MemoryStream([1, 2, 3]);
        Assert.That(async () => await CityDocumentReader.ReadStableSnapshotAsync(
                cancelled, 3, () => 3, cancellation.Token),
            Throws.TypeOf<OperationCanceledException>());
    }

    private static void AssertRejected(byte[] bytes, string expectedCode)
    {
        var exception = Assert.Throws<CityViewerOpenException>(() => new CityDocumentReader().ReadBytes(bytes));
        Assert.That(exception!.Code, Is.EqualTo(expectedCode));
        Assert.That(exception.JsonPointer, Is.Not.Null);
    }

    private static byte[] Rewrite(byte[] source, Action<JsonObject> change, bool rehashCity)
    {
        var root = JsonNode.Parse(source)!.AsObject();
        change(root);
        var options = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        if (rehashCity)
        {
            var cityBytes = Encoding.UTF8.GetBytes(root["city"]!.ToJsonString(options));
            root["resultSha256"] = Convert.ToHexString(SHA256.HashData(cityBytes)).ToLowerInvariant();
        }

        return Encoding.UTF8.GetBytes(root.ToJsonString(options) + "\n");
    }
}
