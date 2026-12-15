using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using WorldAtlas.Observations.Models;

namespace WorldAtlas.Observations.Parsing;

/// <summary>Reads the closed ATLAS observation v1 contracts for demo and explicit Core profiles.</summary>
public sealed class ObservationFileReader
{
    public const int MaximumFileBytes = 4 * 1024 * 1024;
    public const int MaximumDepth = 24;
    public const int MaximumStringLength = 512;
    public const int MaximumHexes = 4096;
    public const int MaximumLocations = 4096;
    public const int MaximumCities = 1024;

    private const string ExpectedSchema = "simulation.lab.observation";
    private const string ExpectedDemoProfile = ObservationProfileNames.Demo;
    private const string ExpectedCoreProfile = ObservationProfileNames.DailyMapAndStock;
    private const string ExpectedCorePopulationProfile = ObservationProfileNames.DailyMapStockAndPopulation;
    private const string ExpectedInputFingerprint = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private static readonly byte[] Utf8Bom = [0xef, 0xbb, 0xbf];
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public ObservationDocument Read(ReadOnlySpan<byte> utf8Bytes, string? sourcePath = null)
    {
        if (utf8Bytes.Length == 0)
        {
            throw Invalid("empty-file", "The observation file is empty.");
        }

        if (utf8Bytes.Length > MaximumFileBytes)
        {
            throw Invalid("file-too-large", $"The observation file exceeds the {MaximumFileBytes:N0} byte limit.");
        }

        if (utf8Bytes.StartsWith(Utf8Bom))
        {
            throw Invalid("utf8-bom", "Observation JSON must be UTF-8 without a byte order mark.");
        }

        string json;
        try
        {
            json = StrictUtf8.GetString(utf8Bytes);
        }
        catch (DecoderFallbackException exception)
        {
            throw Invalid("invalid-utf8", "The observation file is not valid UTF-8.", exception);
        }

        ValidateEscapedUnicodeScalars(utf8Bytes);
        using var document = ParseJson(json);
        var root = document.RootElement;
        RequireObject(root, "$");
        RequireExactProperties(root, "$", "schema", "version", "profile", "sourceKind", "worldId", "runId",
            "observationIndex", "previousDigest", "boundary", "producer", "capabilities");

        var schema = RequiredString(root, "schema", "$.schema");
        if (!StringComparer.Ordinal.Equals(schema, ExpectedSchema))
        {
            throw Invalid("unknown-schema", $"Unsupported schema '{schema}'.");
        }

        var version = RequiredInt32(root, "version", "$.version");
        if (version != 1)
        {
            throw Invalid("unknown-version", $"Unsupported observation version {version}.");
        }

        var profile = RequiredString(root, "profile", "$.profile");
        var sourceKind = profile switch
        {
            ExpectedDemoProfile => ObservationSourceKind.Demo,
            ExpectedCoreProfile => ObservationSourceKind.Core,
            ExpectedCorePopulationProfile => ObservationSourceKind.Core,
            _ => throw Invalid("unsupported-profile", $"Unsupported observation profile '{profile}'.")
        };
        var includesCityPopulation = profile == ExpectedCorePopulationProfile;

        var sourceKindText = RequiredString(root, "sourceKind", "$.sourceKind");
        var expectedSourceKind = sourceKind == ObservationSourceKind.Demo ? "demo" : "core";
        if (!StringComparer.Ordinal.Equals(sourceKindText, expectedSourceKind))
        {
            throw Invalid("invalid-source-kind", $"The {profile} profile must declare sourceKind '{expectedSourceKind}'.");
        }

        if (sourceKind == ObservationSourceKind.Core)
        {
            ValidateCoreStringValues(root);
        }

        var worldId = RequiredIdentity(root, "worldId", "$.worldId", sourceKind);
        var runId = RequiredIdentity(root, "runId", "$.runId", sourceKind);
        if (sourceKind == ObservationSourceKind.Demo &&
            (!StringComparer.Ordinal.Equals(worldId, "demo:world") || !StringComparer.Ordinal.Equals(runId, "demo:run")))
        {
            throw Invalid("foreign-demo-identity", "The frozen ATLAS-A fixture identity must be demo:world / demo:run.");
        }

        if (sourceKind == ObservationSourceKind.Core &&
            (!IsCanonicalPrefixedGuid(worldId, "world:") || !IsCanonicalPrefixedGuid(runId, "run:")))
        {
            throw Invalid("invalid-core-identity", "Core WorldId and runId must use their exact prefix and a nonzero lowercase 32-hex GUID body.");
        }

        var index = RequiredCanonicalNonNegativeInt64(root, "observationIndex", "$.observationIndex");
        var previousDigest = NullableString(root, "previousDigest", "$.previousDigest", allowEmpty: false);
        if (index == 0 && previousDigest is not null)
        {
            throw Invalid("first-observation-predecessor", "Observation index 0 must not declare a predecessor digest.");
        }

        if (index > 0 && !IsLowerSha256(previousDigest))
        {
            throw Invalid("invalid-predecessor-digest", "Observations after index 0 require a lower-case SHA-256 predecessor digest.");
        }

        var boundaryElement = Required(root, "boundary", "$.boundary");
        RequireExactProperties(boundaryElement, "$.boundary", "absoluteDay", "completedSequence");
        var boundary = new ObservationBoundary(
            RequiredCanonicalNonNegativeInt64(boundaryElement, "absoluteDay", "$.boundary.absoluteDay"),
            RequiredCanonicalNonNegativeInt64(boundaryElement, "completedSequence", "$.boundary.completedSequence"));
        if (boundary.CompletedSequence <= 0 ||
            (sourceKind == ObservationSourceKind.Core && boundary.AbsoluteDay <= 0))
        {
            throw Invalid("invalid-completed-boundary", "Core day and completed sequence must be positive; Demo completed sequence must be positive.");
        }

        var producer = ReadProducer(Required(root, "producer", "$.producer"), sourceKind);
        var capabilities = Required(root, "capabilities", "$.capabilities");
        if (includesCityPopulation)
        {
            RequireExactProperties(capabilities, "$.capabilities", "geography/v1", "cities/v1", "city-market-stock/v1", "city-population/v1");
        }
        else
        {
            RequireExactProperties(capabilities, "$.capabilities", "geography/v1", "cities/v1", "city-market-stock/v1");
        }

        var geography = ReadGeography(Required(capabilities, "geography/v1", "$.capabilities.geography/v1"), sourceKind);
        var cities = ReadCities(Required(capabilities, "cities/v1", "$.capabilities.cities/v1"), sourceKind);
        var stock = ReadStock(Required(capabilities, "city-market-stock/v1", "$.capabilities.city-market-stock/v1"), sourceKind);
        var cityPopulation = includesCityPopulation
            ? ReadCityPopulation(Required(capabilities, "city-population/v1", "$.capabilities.city-population/v1"), sourceKind)
            : null;
        ValidateReferences(geography, cities, stock, cityPopulation, sourceKind);

        var digest = Convert.ToHexString(SHA256.HashData(utf8Bytes)).ToLowerInvariant();
        return new ObservationDocument(
            schema,
            version,
            profile,
            sourceKind,
            worldId,
            runId,
            index,
            previousDigest,
            boundary,
            producer,
            geography,
            cities,
            stock,
            cityPopulation,
            digest,
            sourcePath is null ? null : Path.GetFullPath(sourcePath));
    }

    public async Task<ObservationDocument> ReadFileAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 16 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        using var buffer = new MemoryStream(capacity: 64 * 1024);
        var chunk = new byte[16 * 1024];
        while (true)
        {
            var bytesRead = await stream.ReadAsync(chunk, cancellationToken).ConfigureAwait(false);
            if (bytesRead == 0)
            {
                break;
            }

            if (buffer.Length + bytesRead > MaximumFileBytes)
            {
                throw Invalid("file-too-large", $"The observation file exceeds the {MaximumFileBytes:N0} byte limit.");
            }

            buffer.Write(chunk, 0, bytesRead);
        }

        return Read(buffer.GetBuffer().AsSpan(0, checked((int)buffer.Length)), path);
    }

    private static JsonDocument ParseJson(string json)
    {
        try
        {
            return JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = MaximumDepth
            });
        }
        catch (JsonException exception)
        {
            throw Invalid("malformed-json", "The observation file is not valid bounded JSON.", exception);
        }
    }

    private static ProducerMetadata ReadProducer(JsonElement element, ObservationSourceKind sourceKind)
    {
        RequireExactProperties(element, "$.producer", "id", "version", "build", "scenarioId", "scenarioRevision",
            "compositionProfile", "effectiveInputFingerprint");
        var metadata = new ProducerMetadata(
            RequiredIdentity(element, "id", "$.producer.id", sourceKind),
            RequiredInt32(element, "version", "$.producer.version"),
            RequiredIdentity(element, "build", "$.producer.build", sourceKind),
            RequiredIdentity(element, "scenarioId", "$.producer.scenarioId", sourceKind),
            RequiredIdentity(element, "scenarioRevision", "$.producer.scenarioRevision", sourceKind),
            RequiredIdentity(element, "compositionProfile", "$.producer.compositionProfile", sourceKind),
            RequiredIdentity(element, "effectiveInputFingerprint", "$.producer.effectiveInputFingerprint", sourceKind));

        var valid = sourceKind == ObservationSourceKind.Demo
            ? metadata.Id == "atlas.demo" && metadata.Version == 1 && metadata.Build == "fixture-v1" &&
              metadata.ScenarioId == "demo-map" && metadata.ScenarioRevision == "1" &&
              metadata.CompositionProfile == "demo" && metadata.EffectiveInputFingerprint == ExpectedInputFingerprint
            : metadata.Id == "simulation.lab" && metadata.Version == 1 && IsLowerSha256(metadata.Build) &&
              metadata.ScenarioId == "selected-daily-stock" && metadata.ScenarioRevision == "1" &&
              metadata.CompositionProfile == "UnityBootstrap-Daily-v1" && IsLowerSha256(metadata.EffectiveInputFingerprint);
        if (!valid)
        {
            throw Invalid(sourceKind == ObservationSourceKind.Demo ? "unsupported-demo-producer" : "unsupported-core-producer",
                sourceKind == ObservationSourceKind.Demo
                    ? "The producer identity does not match the frozen ATLAS-A Demo fixture."
                    : "The producer identity does not match the approved LAB-OBS-A Daily-v1 profile.");
        }

        return metadata;
    }

    private static GeographyCapability ReadGeography(JsonElement element, ObservationSourceKind sourceKind)
    {
        const string path = "$.capabilities.geography/v1";
        RequireExactProperties(element, path, "scope", "coverage", "sourceStamp", "hexes", "locations");
        var scope = RequiredIdentity(element, "scope", path + ".scope", sourceKind);
        var coverage = RequiredCoverage(element, "coverage", path + ".coverage");
        var sourceStamp = sourceKind == ObservationSourceKind.Demo
            ? ReadDemoSourceStamp(element, path)
            : ReadCoreSourceStamp(element, path, "spatialRevision");
        if (scope != "registered-geography" || coverage != CapabilityCoverage.Complete ||
            (sourceKind == ObservationSourceKind.Demo && sourceStamp is not null))
        {
            throw Invalid("invalid-geography-scope", "Geography must be complete registered-geography with the source stamp required by its profile.");
        }

        var hexElements = RequiredArray(element, "hexes", path + ".hexes", MaximumHexes);
        var hexes = ImmutableArray.CreateBuilder<HexFact>(hexElements.Count);
        var hexIds = new HashSet<string>(StringComparer.Ordinal);
        var coordinates = new HashSet<(int Q, int R)>();
        for (var index = 0; index < hexElements.Count; index++)
        {
            var itemPath = $"{path}.hexes[{index}]";
            var item = hexElements[index];
            RequireExactProperties(item, itemPath, "hexId", "q", "r", "terrainId", "terrainRevision");
            var hexId = RequiredIdentity(item, "hexId", itemPath + ".hexId", sourceKind);
            if (!hexIds.Add(hexId))
            {
                throw Invalid("duplicate-hex-id", $"Duplicate Hex identity '{hexId}'.");
            }

            var q = NullableInt32(item, "q", itemPath + ".q", rejectAlternateInteger: sourceKind == ObservationSourceKind.Core);
            var r = NullableInt32(item, "r", itemPath + ".r", rejectAlternateInteger: sourceKind == ObservationSourceKind.Core);
            var terrainId = NullableIdentity(item, "terrainId", itemPath + ".terrainId", sourceKind);
            var terrainRevision = NullableIdentity(item, "terrainRevision", itemPath + ".terrainRevision", sourceKind);
            var allNull = q is null && r is null && terrainId is null && terrainRevision is null;
            var allKnown = q is not null && r is not null && terrainId is not null && terrainRevision is not null;
            if (!allNull && !allKnown)
            {
                throw Invalid("partial-hex-coordinate", $"{itemPath} must contain all coordinate/terrain fields or all null fields.");
            }

            if (q is not null && r is not null && !coordinates.Add((q.Value, r.Value)))
            {
                throw Invalid("duplicate-hex-coordinate", $"Duplicate axial coordinate ({q},{r}).");
            }

            hexes.Add(new HexFact(hexId, q, r, terrainId, terrainRevision));
        }

        var locationElements = RequiredArray(element, "locations", path + ".locations", MaximumLocations);
        var locations = ImmutableArray.CreateBuilder<LocationFact>(locationElements.Count);
        var locationIds = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < locationElements.Count; index++)
        {
            var itemPath = $"{path}.locations[{index}]";
            var item = locationElements[index];
            RequireExactProperties(item, itemPath, "locationId", "anchorHexId");
            var id = RequiredIdentity(item, "locationId", itemPath + ".locationId", sourceKind);
            if (!locationIds.Add(id))
            {
                throw Invalid("duplicate-location-id", $"Duplicate Location identity '{id}'.");
            }

            locations.Add(new LocationFact(id, RequiredIdentity(item, "anchorHexId", itemPath + ".anchorHexId", sourceKind)));
        }

        return new GeographyCapability(scope, coverage, sourceStamp, hexes.MoveToImmutable(), locations.MoveToImmutable());
    }

    private static CitiesCapability ReadCities(JsonElement element, ObservationSourceKind sourceKind)
    {
        const string path = "$.capabilities.cities/v1";
        RequireExactProperties(element, path, "scope", "coverage", "sourceStamp", "bindingCoverage", "rows");
        var scope = RequiredIdentity(element, "scope", path + ".scope", sourceKind);
        var coverage = RequiredCoverage(element, "coverage", path + ".coverage");
        var sourceStamp = sourceKind == ObservationSourceKind.Demo
            ? ReadDemoSourceStamp(element, path)
            : ReadCoreSourceStamp(element, path, "identityIndexRevision", "anchorRevision");
        var bindingCoverage = RequiredCoverage(element, "bindingCoverage", path + ".bindingCoverage");
        if (scope != "world-city-roster" || coverage != CapabilityCoverage.Complete ||
            (sourceKind == ObservationSourceKind.Demo && sourceStamp is not null) ||
            bindingCoverage != CapabilityCoverage.Complete)
        {
            throw Invalid("invalid-city-scope", "Cities must be a complete world-city-roster with complete binding coverage and the source stamp required by its profile.");
        }

        var items = RequiredArray(element, "rows", path + ".rows", MaximumCities);
        var rows = ImmutableArray.CreateBuilder<CityFact>(items.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < items.Count; index++)
        {
            var itemPath = $"{path}.rows[{index}]";
            var item = items[index];
            RequireExactProperties(item, itemPath, "cityId", "label", "p8LocationId");
            var id = RequiredIdentity(item, "cityId", itemPath + ".cityId", sourceKind);
            if (!ids.Add(id))
            {
                throw Invalid("duplicate-city-id", $"Duplicate City identity '{id}'.");
            }

            rows.Add(new CityFact(
                id,
                NullableString(item, "label", itemPath + ".label", allowEmpty: sourceKind == ObservationSourceKind.Demo),
                NullableIdentity(item, "p8LocationId", itemPath + ".p8LocationId", sourceKind)));
        }

        return new CitiesCapability(scope, coverage, sourceStamp, bindingCoverage, rows.MoveToImmutable());
    }

    private static CityMarketStockCapability ReadStock(JsonElement element, ObservationSourceKind sourceKind)
    {
        const string path = "$.capabilities.city-market-stock/v1";
        RequireExactProperties(element, path, "scope", "coverage", "sourceStamp", "rows");
        var scopeElement = Required(element, "scope", path + ".scope");
        RequireExactProperties(scopeElement, path + ".scope", "cityId", "itemDefinitionId");
        var scope = new StockScope(
            RequiredIdentity(scopeElement, "cityId", path + ".scope.cityId", sourceKind),
            RequiredIdentity(scopeElement, "itemDefinitionId", path + ".scope.itemDefinitionId", sourceKind));
        var coverage = RequiredCoverage(element, "coverage", path + ".coverage");
        var sourceStamp = sourceKind == ObservationSourceKind.Demo
            ? ReadDemoSourceStamp(element, path)
            : ReadCoreSourceStamp(element, path, "marketRevision");
        if (coverage != CapabilityCoverage.Complete || (sourceKind == ObservationSourceKind.Demo && sourceStamp is not null))
        {
            throw Invalid("invalid-stock-scope", "City market stock must be complete within its named scope and use the source stamp required by its profile.");
        }

        var items = RequiredArray(element, "rows", path + ".rows", 1);
        var rows = ImmutableArray.CreateBuilder<StockRow>(items.Count);
        var keys = new HashSet<(string CityId, string ItemDefinitionId)>();
        for (var index = 0; index < items.Count; index++)
        {
            var itemPath = $"{path}.rows[{index}]";
            var item = items[index];
            RequireExactProperties(item, itemPath, "cityId", "itemDefinitionId", "quantity");
            var cityId = RequiredIdentity(item, "cityId", itemPath + ".cityId", sourceKind);
            var itemId = RequiredIdentity(item, "itemDefinitionId", itemPath + ".itemDefinitionId", sourceKind);
            if (!StringComparer.Ordinal.Equals(cityId, scope.CityId) || !StringComparer.Ordinal.Equals(itemId, scope.ItemDefinitionId))
            {
                throw Invalid("stock-row-outside-scope", $"{itemPath} does not match the declared stock scope.");
            }

            if (!keys.Add((cityId, itemId)))
            {
                throw Invalid("duplicate-stock-row", "The stock scope contains a duplicate row.");
            }

            var quantity = RequiredNonNegativeInt64(item, "quantity", itemPath + ".quantity",
                rejectAlternateInteger: sourceKind == ObservationSourceKind.Core);
            if (sourceKind == ObservationSourceKind.Core && quantity > int.MaxValue)
            {
                throw Invalid("invalid-core-stock-quantity", $"{itemPath}.quantity exceeds the LAB-OBS-A Int32 quantity limit.");
            }

            rows.Add(new StockRow(cityId, itemId, quantity));
        }

        return new CityMarketStockCapability(scope, coverage, sourceStamp, rows.MoveToImmutable());
    }

    private static CityPopulationCapability ReadCityPopulation(JsonElement element, ObservationSourceKind sourceKind)
    {
        const string path = "$.capabilities.city-population/v1";
        RequireExactProperties(element, path, "scope", "coverage", "rows");
        var scope = RequiredIdentity(element, "scope", path + ".scope", sourceKind);
        var coverage = RequiredCoverage(element, "coverage", path + ".coverage");
        if (sourceKind != ObservationSourceKind.Core || scope != "world-city-roster" || coverage != CapabilityCoverage.Complete)
        {
            throw Invalid("invalid-population-scope", "City population must be a complete Core world-city-roster capability.");
        }

        var items = RequiredArray(element, "rows", path + ".rows", MaximumCities);
        var rows = ImmutableArray.CreateBuilder<CityPopulationRow>(items.Count);
        string? previousCityId = null;
        for (var index = 0; index < items.Count; index++)
        {
            var itemPath = $"{path}.rows[{index}]";
            var item = items[index];
            RequireExactProperties(item, itemPath, "cityId", "population", "populationRevision");
            var cityId = RequiredIdentity(item, "cityId", itemPath + ".cityId", sourceKind);
            if (previousCityId is not null && StringComparer.Ordinal.Compare(previousCityId, cityId) >= 0)
            {
                throw Invalid("unordered-population-rows", "City population rows must be unique and sorted by ordinal City identity.");
            }

            var populationElement = Required(item, "population", itemPath + ".population");
            if (populationElement.ValueKind != JsonValueKind.Number ||
                !populationElement.TryGetInt32(out var population) ||
                !IsCanonicalJsonInteger(populationElement.GetRawText(), allowNegative: false))
            {
                throw Invalid("invalid-population", $"{itemPath}.population must be a non-negative Int32 aggregate.");
            }

            var revisionText = RequiredString(item, "populationRevision", itemPath + ".populationRevision");
            _ = RequiredCanonicalNonNegativeInt64(item, "populationRevision", itemPath + ".populationRevision");
            rows.Add(new CityPopulationRow(cityId, population, revisionText));
            previousCityId = cityId;
        }

        return new CityPopulationCapability(scope, coverage, rows.MoveToImmutable());
    }

    private static void ValidateReferences(GeographyCapability geography, CitiesCapability cities, CityMarketStockCapability stock,
        CityPopulationCapability? cityPopulation, ObservationSourceKind sourceKind)
    {
        var hexIds = geography.Hexes.Select(hex => hex.HexId).ToHashSet(StringComparer.Ordinal);
        var locationIds = geography.Locations.Select(location => location.LocationId).ToHashSet(StringComparer.Ordinal);
        var cityIds = cities.Rows.Select(city => city.CityId).ToHashSet(StringComparer.Ordinal);

        foreach (var location in geography.Locations)
        {
            if (!hexIds.Contains(location.AnchorHexId))
            {
                throw Invalid("dangling-location-anchor", $"Location '{location.LocationId}' refers to missing Hex '{location.AnchorHexId}'.");
            }
        }

        foreach (var city in cities.Rows)
        {
            if (city.P8LocationId is not null && !locationIds.Contains(city.P8LocationId))
            {
                throw Invalid("dangling-city-location", $"City '{city.CityId}' refers to missing Location '{city.P8LocationId}'.");
            }
        }

        if (sourceKind == ObservationSourceKind.Core)
        {
            var boundLocations = new HashSet<string>(StringComparer.Ordinal);
            foreach (var city in cities.Rows)
            {
                if (city.P8LocationId is not null && !boundLocations.Add(city.P8LocationId))
                {
                    throw Invalid("duplicate-city-location-binding", "A complete Core City binding scope permits at most one City per Location.");
                }
            }
        }

        if (!cityIds.Contains(stock.Scope.CityId))
        {
            throw Invalid("dangling-stock-city", $"Stock scope refers to missing City '{stock.Scope.CityId}'.");
        }

        if (cityPopulation is not null)
        {
            var populationIds = cityPopulation.Rows.Select(row => row.CityId).ToHashSet(StringComparer.Ordinal);
            if (populationIds.Count != cityIds.Count || !populationIds.SetEquals(cityIds))
            {
                throw Invalid("incomplete-population-roster", "Complete City population coverage must contain exactly one row for every City in the same observation roster.");
            }

            if (cities.SourceStamp?.GetRevision("identityIndexRevision") is null)
            {
                throw Invalid("missing-population-roster-revision", "City population rows must bind to the identity-index revision carried by cities/v1 in the same observation.");
            }
        }
    }

    private static CapabilitySourceStamp? ReadDemoSourceStamp(JsonElement parent, string path)
    {
        var value = Required(parent, "sourceStamp", path + ".sourceStamp");
        if (value.ValueKind != JsonValueKind.Null)
        {
            throw Invalid("invalid-demo-source-stamp", $"{path}.sourceStamp must be null in the Demo profile.");
        }

        return null;
    }

    private static CapabilitySourceStamp ReadCoreSourceStamp(JsonElement parent, string path, params string[] revisionNames)
    {
        var stampPath = path + ".sourceStamp";
        var element = Required(parent, "sourceStamp", stampPath);
        RequireExactProperties(element, stampPath, revisionNames);
        var revisions = ImmutableSortedDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        foreach (var name in revisionNames)
        {
            var revision = RequiredCanonicalNonNegativeInt64(element, name, stampPath + "." + name);
            revisions.Add(name, revision.ToString(CultureInfo.InvariantCulture));
        }

        return new CapabilitySourceStamp(revisions.ToImmutable());
    }

    private static void ValidateCoreStringValues(JsonElement element, string path = "$")
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    ValidateCoreString(property.Name, path + ".<property>");
                    ValidateCoreStringValues(property.Value, path + "." + property.Name);
                }

                break;
            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                {
                    ValidateCoreStringValues(item, $"{path}[{index++}]");
                }

                break;
            case JsonValueKind.String:
                ValidateCoreString(element.GetString()!, path);
                break;
        }
    }

    private static void ValidateCoreString(string value, string path)
    {
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsControl(character))
            {
                throw Invalid("control-character", $"{path} contains a control character.");
            }

            if (char.IsHighSurrogate(character))
            {
                if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1]))
                {
                    throw Invalid("invalid-unicode-scalar", $"{path} contains an unpaired Unicode surrogate.");
                }

                index++;
            }
            else if (char.IsLowSurrogate(character))
            {
                throw Invalid("invalid-unicode-scalar", $"{path} contains an unpaired Unicode surrogate.");
            }
        }
    }

    private static void ValidateEscapedUnicodeScalars(ReadOnlySpan<byte> utf8Bytes)
    {
        var inString = false;
        for (var index = 0; index < utf8Bytes.Length; index++)
        {
            var current = utf8Bytes[index];
            if (!inString)
            {
                if (current == (byte)'"')
                {
                    inString = true;
                }

                continue;
            }

            if (current == (byte)'"')
            {
                inString = false;
                continue;
            }

            if (current != (byte)'\\' || index + 1 >= utf8Bytes.Length)
            {
                continue;
            }

            if (utf8Bytes[index + 1] != (byte)'u')
            {
                index++;
                continue;
            }

            if (!TryReadHexCodeUnit(utf8Bytes, index + 2, out var codeUnit))
            {
                index++;
                continue;
            }

            if (char.IsHighSurrogate((char)codeUnit))
            {
                var lowEscape = index + 6;
                if (lowEscape + 5 >= utf8Bytes.Length || utf8Bytes[lowEscape] != (byte)'\\' ||
                    utf8Bytes[lowEscape + 1] != (byte)'u' || !TryReadHexCodeUnit(utf8Bytes, lowEscape + 2, out var lowUnit) ||
                    !char.IsLowSurrogate((char)lowUnit))
                {
                    throw Invalid("invalid-unicode-scalar", "The observation contains an unpaired escaped Unicode surrogate.");
                }

                index = lowEscape + 5;
            }
            else if (char.IsLowSurrogate((char)codeUnit))
            {
                throw Invalid("invalid-unicode-scalar", "The observation contains an unpaired escaped Unicode surrogate.");
            }
            else
            {
                index += 5;
            }
        }
    }

    private static bool TryReadHexCodeUnit(ReadOnlySpan<byte> bytes, int start, out ushort codeUnit)
    {
        codeUnit = 0;
        if (start + 4 > bytes.Length)
        {
            return false;
        }

        for (var offset = 0; offset < 4; offset++)
        {
            var value = bytes[start + offset] switch
            {
                >= (byte)'0' and <= (byte)'9' => bytes[start + offset] - (byte)'0',
                >= (byte)'a' and <= (byte)'f' => bytes[start + offset] - (byte)'a' + 10,
                >= (byte)'A' and <= (byte)'F' => bytes[start + offset] - (byte)'A' + 10,
                _ => -1
            };
            if (value < 0)
            {
                return false;
            }

            codeUnit = (ushort)((codeUnit << 4) | value);
        }

        return true;
    }

    private static bool IsCanonicalPrefixedGuid(string value, string prefix)
    {
        if (!value.StartsWith(prefix, StringComparison.Ordinal) || value.Length != prefix.Length + 32)
        {
            return false;
        }

        var body = value.AsSpan(prefix.Length);
        var isNonzero = false;
        foreach (var character in body)
        {
            if (!((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')))
            {
                return false;
            }

            isNonzero |= character != '0';
        }

        return isNonzero;
    }

    private static bool IsCanonicalJsonInteger(string token, bool allowNegative)
    {
        if (token.Length == 0)
        {
            return false;
        }

        var start = token[0] == '-' ? 1 : 0;
        if ((start == 1 && !allowNegative) || start == token.Length ||
            (token[start] == '0' && token.Length - start > 1) || token == "-0")
        {
            return false;
        }

        for (var index = start; index < token.Length; index++)
        {
            if (token[index] is < '0' or > '9')
            {
                return false;
            }
        }

        return true;
    }

    private static void RequireExactProperties(JsonElement element, string path, params string[] expected)
    {
        RequireObject(element, path);
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            if (!names.Add(property.Name))
            {
                throw Invalid("duplicate-property", $"{path} contains duplicate property '{property.Name}'.");
            }
        }

        var expectedSet = expected.ToHashSet(StringComparer.Ordinal);
        var unknown = names.Except(expectedSet, StringComparer.Ordinal).FirstOrDefault();
        if (unknown is not null)
        {
            throw Invalid("unknown-property", $"{path} contains unsupported property '{unknown}'.");
        }

        var missing = expectedSet.Except(names, StringComparer.Ordinal).FirstOrDefault();
        if (missing is not null)
        {
            throw Invalid("missing-property", $"{path} is missing required property '{missing}'.");
        }
    }

    private static JsonElement Required(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out var value))
        {
            throw Invalid("missing-property", $"{path} is required.");
        }

        return value;
    }

    private static List<JsonElement> RequiredArray(JsonElement parent, string name, string path, int maximumCount)
    {
        var element = Required(parent, name, path);
        if (element.ValueKind != JsonValueKind.Array)
        {
            throw Invalid("invalid-array", $"{path} must be an array.");
        }

        var values = element.EnumerateArray().ToList();
        if (values.Count > maximumCount)
        {
            throw Invalid("too-many-rows", $"{path} contains more than {maximumCount:N0} rows.");
        }

        return values;
    }

    private static string? NullableIdentity(
        JsonElement parent, string name, string path, ObservationSourceKind sourceKind)
    {
        var value = NullableString(parent, name, path, allowEmpty: false);
        if (value is not null)
        {
            ValidateIdentityToken(value, path, sourceKind);
        }

        return value;
    }

    private static string RequiredIdentity(
        JsonElement parent, string name, string path, ObservationSourceKind sourceKind)
    {
        var value = RequiredString(parent, name, path);
        if (string.IsNullOrWhiteSpace(value))
        {
            throw Invalid("blank-identity", $"{path} must not be blank.");
        }

        ValidateIdentityToken(value, path, sourceKind);
        return value;
    }

    private static void ValidateIdentityToken(string value, string path, ObservationSourceKind sourceKind)
    {
        if (sourceKind == ObservationSourceKind.Core && LooksLikeFileSystemPathIdentity(value))
        {
            throw Invalid("invalid-core-identity", $"{path} must be a Core identity token, not a filesystem path.");
        }
    }

    private static bool LooksLikeFileSystemPathIdentity(string value)
    {
        if (value.StartsWith("/", StringComparison.Ordinal) ||
            value.Contains('\\') ||
            value.StartsWith("~/", StringComparison.Ordinal) ||
            value.StartsWith("./", StringComparison.Ordinal) ||
            value.StartsWith("../", StringComparison.Ordinal) ||
            value.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (value.Length >= 2 &&
            (value[0] is >= 'A' and <= 'Z' or >= 'a' and <= 'z') &&
            value[1] == ':')
        {
            return true;
        }

        return value.Split('/').Any(segment => segment is "." or "..");
    }

    private static string RequiredString(JsonElement parent, string name, string path)
    {
        var value = Required(parent, name, path);
        if (value.ValueKind != JsonValueKind.String)
        {
            throw Invalid("invalid-string", $"{path} must be a string.");
        }

        var text = value.GetString()!;
        if (text.Length > MaximumStringLength)
        {
            throw Invalid("string-too-long", $"{path} exceeds {MaximumStringLength} UTF-16 code units.");
        }

        return text;
    }

    private static string? NullableString(JsonElement parent, string name, string path, bool allowEmpty)
    {
        var value = Required(parent, name, path);
        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            throw Invalid("invalid-string", $"{path} must be a string or null.");
        }

        var text = value.GetString()!;
        if (text.Length > MaximumStringLength)
        {
            throw Invalid("string-too-long", $"{path} exceeds {MaximumStringLength} UTF-16 code units.");
        }

        if (!allowEmpty && string.IsNullOrWhiteSpace(text))
        {
            throw Invalid("blank-identity", $"{path} must not be blank when present.");
        }

        return text;
    }

    private static int RequiredInt32(JsonElement parent, string name, string path)
    {
        var value = Required(parent, name, path);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number))
        {
            throw Invalid("invalid-integer", $"{path} must be an Int32 JSON number.");
        }

        return number;
    }

    private static int? NullableInt32(JsonElement parent, string name, string path, bool rejectAlternateInteger = false)
    {
        var value = Required(parent, name, path);
        if (value.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out var number) ||
            (rejectAlternateInteger && !IsCanonicalJsonInteger(value.GetRawText(), allowNegative: true)))
        {
            throw Invalid("invalid-integer", $"{path} must be an Int32 JSON number or null.");
        }

        return number;
    }

    private static long RequiredNonNegativeInt64(JsonElement parent, string name, string path, bool rejectAlternateInteger = false)
    {
        var value = Required(parent, name, path);
        if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var number) || number < 0 ||
            (rejectAlternateInteger && !IsCanonicalJsonInteger(value.GetRawText(), allowNegative: false)))
        {
            throw Invalid("invalid-quantity", $"{path} must be a non-negative Int64 JSON number.");
        }

        return number;
    }

    private static long RequiredCanonicalNonNegativeInt64(JsonElement parent, string name, string path)
    {
        var value = RequiredString(parent, name, path);
        if (value.Length == 0 || (value.Length > 1 && value[0] == '0') ||
            !long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 0)
        {
            throw Invalid("invalid-decimal-string", $"{path} must be a canonical non-negative Int64 decimal string.");
        }

        return number;
    }

    private static CapabilityCoverage RequiredCoverage(JsonElement parent, string name, string path)
    {
        return RequiredString(parent, name, path) switch
        {
            "complete" => CapabilityCoverage.Complete,
            "unsupported" => CapabilityCoverage.Unsupported,
            "not-included" => CapabilityCoverage.NotIncluded,
            var value => throw Invalid("invalid-coverage", $"{path} has unknown coverage '{value}'.")
        };
    }

    private static bool IsLowerSha256(string? value)
    {
        if (value is null || value.Length != 64)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!((character >= '0' && character <= '9') || (character >= 'a' && character <= 'f')))
            {
                return false;
            }
        }

        return true;
    }

    private static void RequireObject(JsonElement element, string path)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            throw Invalid("invalid-object", $"{path} must be an object.");
        }
    }

    private static ObservationValidationException Invalid(string code, string message, Exception? inner = null) =>
        inner is null
            ? new ObservationValidationException(code, message)
            : new ObservationValidationException(code, message, inner);
}
