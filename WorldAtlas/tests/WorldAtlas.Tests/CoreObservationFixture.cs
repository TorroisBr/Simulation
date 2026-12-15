using System.Text.Json;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Parsing;

namespace WorldAtlas.Tests;

internal static class CoreObservationFixture
{
    public const string WorldId = "world:11111111111111111111111111111111";
    public const string RunId = "run:22222222222222222222222222222222";
    public const string BuildDigest = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    public const string EffectiveInputDigest = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    private static readonly ObservationFileReader Reader = new();

    public static byte[] Create(
        string profile = "atlas.daily-map-stock/v1",
        string sourceKind = "core",
        string worldId = WorldId,
        string runId = RunId,
        string producerId = "simulation.lab",
        string build = BuildDigest,
        string effectiveInputFingerprint = EffectiveInputDigest,
        long index = 0,
        string? previousDigest = null,
        long day = 1,
        long sequence = 1,
        string cityId = "city-1",
        string itemId = "TRIGO",
        long quantity = 20,
        string marketRevision = "1",
        string spatialRevision = "1",
        string identityIndexRevision = "1",
        string anchorRevision = "0",
        string? cityLocationId = null,
        bool includeStockRow = true,
        string? geographyScope = "registered-geography",
        string? cityScope = "world-city-roster",
        string terrainRevision = "1",
        int population = 0,
        string populationRevision = "1",
        IReadOnlyList<CityPopulationRow>? populationRows = null,
        IReadOnlyList<string>? cityIds = null)
    {
        var rosterCityIds = cityIds ?? [cityId];
        object[] stockRows = includeStockRow
            ? [new { cityId, itemDefinitionId = itemId, quantity }]
            : [];
        var capabilities = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["geography/v1"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["scope"] = geographyScope,
                ["coverage"] = "complete",
                ["sourceStamp"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["spatialRevision"] = spatialRevision
                },
                ["hexes"] = new object[]
                {
                    new { hexId = "hex-1", q = 0, r = 0, terrainId = "plain", terrainRevision }
                },
                ["locations"] = new object[] { new { locationId = "location-1", anchorHexId = "hex-1" } }
            },
            ["cities/v1"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["scope"] = cityScope,
                ["coverage"] = "complete",
                ["sourceStamp"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["identityIndexRevision"] = identityIndexRevision,
                    ["anchorRevision"] = anchorRevision
                },
                ["bindingCoverage"] = "complete",
                ["rows"] = rosterCityIds.Select(id => (object)new
                {
                    cityId = id,
                    label = StringComparer.Ordinal.Equals(id, cityId) ? "Field Town" : id,
                    p8LocationId = StringComparer.Ordinal.Equals(id, cityId) ? cityLocationId : null
                }).ToArray()
            },
            ["city-market-stock/v1"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["scope"] = new { cityId, itemDefinitionId = itemId },
                ["coverage"] = "complete",
                ["sourceStamp"] = new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["marketRevision"] = marketRevision
                },
                ["rows"] = stockRows
            }
        };
        if (profile == ObservationProfileNames.DailyMapStockAndPopulation)
        {
            var rows = populationRows?.Select(row => (object)new
            {
                cityId = row.CityId,
                population = row.Population,
                populationRevision = row.PopulationRevision
            }).ToArray() ?? rosterCityIds.Select(id => (object)new
            {
                cityId = id,
                population,
                populationRevision
            }).ToArray();
            capabilities["city-population/v1"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["scope"] = "world-city-roster",
                ["coverage"] = "complete",
                ["rows"] = rows
            };
        }

        var root = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["schema"] = "simulation.lab.observation",
            ["version"] = 1,
            ["profile"] = profile,
            ["sourceKind"] = sourceKind,
            ["worldId"] = worldId,
            ["runId"] = runId,
            ["observationIndex"] = index.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["previousDigest"] = previousDigest,
            ["boundary"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["absoluteDay"] = day.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["completedSequence"] = sequence.ToString(System.Globalization.CultureInfo.InvariantCulture)
            },
            ["producer"] = new Dictionary<string, object?>(StringComparer.Ordinal)
            {
                ["id"] = producerId,
                ["version"] = 1,
                ["build"] = build,
                ["scenarioId"] = "selected-daily-stock",
                ["scenarioRevision"] = "1",
                ["compositionProfile"] = "UnityBootstrap-Daily-v1",
                ["effectiveInputFingerprint"] = effectiveInputFingerprint
            },
            ["capabilities"] = capabilities
        };

        return JsonSerializer.SerializeToUtf8Bytes(root);
    }

    public static (ObservationDocument Before, ObservationDocument After) ReadPair(
        long beforeQuantity = 20,
        long afterQuantity = 25,
        string beforeMarketRevision = "1",
        string afterMarketRevision = "2")
    {
        var beforeBytes = Create(quantity: beforeQuantity, marketRevision: beforeMarketRevision);
        var before = Reader.Read(beforeBytes);
        var afterBytes = Create(index: 1, previousDigest: before.RawDigest, day: 2, sequence: 2,
            quantity: afterQuantity, marketRevision: afterMarketRevision);
        return (before, Reader.Read(afterBytes));
    }
}
