using System.Globalization;
using City.Core;
using City.ProjectFiles;
using NUnit.Framework;

namespace City.Tests;

[TestFixture]
public sealed class CityGenerationTests
{
    [Test]
    public void Rules_manifest_hash_matches_the_pinned_contract()
    {
        var manifest = System.Text.Encoding.UTF8.GetBytes(CityContract.RulesManifest + "\n");
        Assert.That(CityContract.Sha256Hex(manifest), Is.EqualTo(CityContract.ExpectedRulesSha256));
    }

    [Test]
    public void Park_miller_sequence_matches_seed_zero_vector()
    {
        var random = new CityGenerator.ParkMiller(0);
        var expected = new long[] { 48_271, 182_605_794, 1_291_394_886, 1_914_720_637, 2_078_669_041, 407_355_683, 1_105_902_161, 854_716_505, 564_586_691 };

        foreach (var state in expected)
        {
            _ = random.Next(3);
            Assert.That(random.State, Is.EqualTo(state));
        }
    }

    [TestCase(0, 1, 48_271)]
    [TestCase(-1, 2_147_483_646, 2_147_435_376)]
    [TestCase(long.MaxValue, 8, 386_168)]
    [TestCase(long.MinValue, 2_147_483_639, 2_147_097_479)]
    public void Seed_endpoints_have_canonical_initial_and_first_states(long seed, long initial, long first)
    {
        var random = new CityGenerator.ParkMiller(seed);
        Assert.That(random.State, Is.EqualTo(initial));
        _ = random.Next(3);
        Assert.That(random.State, Is.EqualTo(first));
    }

    [TestCase(0, "seed-0.city.json", 4505, "886d71e840d8c3fdf8bff3bab9bf009c2b8a3c6ea8d92cf832b343f6512d2251")]
    [TestCase(-1, "seed-minus-1.city.json", 4516, "2c6a19c71ab2cf687661c5af33ac805af839f0d3accbdda32e1ac96cd651ec9b")]
    [TestCase(long.MaxValue, "seed-max.city.json", 4558, "fbf680bedfe8b483663e1899ce9bb3eba81027231a8b562520e7f9bf93027d0a")]
    [TestCase(long.MinValue, "seed-min.city.json", 4559, "30d5a80a149a9eb7e712c6dc45237dd7181075f325ecc468868be45cdd296dba")]
    public void Generation_matches_golden_bytes(long seed, string fileName, int expectedLength, string expectedSha256)
    {
        var generated = CityGenerator.TryGenerate(seed);
        Assert.That(generated.Succeeded, Is.True, generated.Error?.Message);
        Assert.That(generated.DrawCount, Is.EqualTo(76));

        var encoded = CityProjectCodec.TryEncode(generated.Document);
        Assert.That(encoded.Succeeded, Is.True, encoded.Error?.Message);
        Assert.That(encoded.Bytes, Has.Length.EqualTo(expectedLength));
        Assert.That(CityContract.Sha256Hex(encoded.Bytes!), Is.EqualTo(expectedSha256));

        var goldenPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Golden", fileName);
        Assert.That(File.Exists(goldenPath), Is.True, $"Golden fixture not found: {goldenPath}");
        Assert.That(encoded.Bytes, Is.EqualTo(File.ReadAllBytes(goldenPath)));
    }

    [Test]
    public void Seed_zero_matches_documented_geometry_and_entity_facts()
    {
        var generated = CityGenerator.TryGenerate(0);
        Assert.That(generated.Succeeded, Is.True, generated.Error?.Message);
        var city = generated.Document!;

        Assert.That(city.DocumentId, Is.EqualTo("city.orthogonal-grid/v1/0"));
        Assert.That(city.Intersections.Count, Is.EqualTo(9));
        Assert.That(city.Streets.Count, Is.EqualTo(12));
        Assert.That(city.Blocks.Count, Is.EqualTo(4));
        Assert.That(city.Lots.Count, Is.EqualTo(16));
        Assert.That(city.Buildings.Count, Is.EqualTo(16));
        Assert.That(city.Intersections.Where(item => item.Id!.StartsWith("n-0-", StringComparison.Ordinal)).Select(item => item.X), Is.EqualTo(new long[] { 400, 8200, 15000 }));
        Assert.That(city.Intersections.Where(item => item.Id!.StartsWith("n-", StringComparison.Ordinal) && item.Id!.EndsWith("-0", StringComparison.Ordinal)).Select(item => item.Y), Is.EqualTo(new long[] { 400, 6200, 13000 }));
        Assert.That(city.Blocks.Single(item => item.Id == "b-0-0").Rect, Is.EqualTo(new CityRect(800, 800, 7800, 5800)));
        Assert.That(city.Lots.Single(item => item.Id == "l-0-0-0-0"), Has.Property(nameof(CityLot.FrontStreetId)).EqualTo("h-0-0"));
        Assert.That(city.Lots.Single(item => item.Id == "l-0-0-0-0").Rect, Is.EqualTo(new CityRect(800, 800, 4300, 3300)));
        Assert.That(city.Buildings.Single(item => item.Id == "f-0-0-0-0").Rect, Is.EqualTo(new CityRect(1744, 1572, 3844, 2772)));
    }

    [Test]
    public void Canonical_bytes_do_not_depend_on_current_culture()
    {
        var generated = CityGenerator.TryGenerate(long.MinValue);
        Assert.That(generated.Succeeded, Is.True);
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("pt-BR");
            var portuguese = CityProjectCodec.TryEncode(generated.Document);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
            var arabic = CityProjectCodec.TryEncode(generated.Document);
            Assert.That(portuguese.Succeeded, Is.True);
            Assert.That(arabic.Succeeded, Is.True);
            Assert.That(arabic.Bytes, Is.EqualTo(portuguese.Bytes));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
