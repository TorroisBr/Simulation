using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

internal sealed class ConnectedWorldAtlasObservation
{
    internal DailyV1AtlasObservation DailyObservation { get; }
    internal ConnectedWorldOwnerSnapshot OwnerSnapshot { get; }
    internal string CityRuntimeId => OwnerSnapshot.CityRuntimeId;
    internal string CityLocationId => OwnerSnapshot.CityLocationId;
    internal string SiteRuntimeId => OwnerSnapshot.SiteRuntimeId;
    internal string SiteInstanceId => OwnerSnapshot.SiteInstanceId;
    internal string SiteDefinitionId => OwnerSnapshot.SiteDefinitionId;
    internal string SiteLocationId => OwnerSnapshot.SiteLocationId;
    internal string TopologyStamp => OwnerSnapshot.TopologyStamp;

    internal ConnectedWorldAtlasObservation(
        DailyV1AtlasObservation dailyObservation,
        ConnectedWorldOwnerSnapshot ownerSnapshot)
    {
        DailyObservation = dailyObservation ?? throw new ArgumentNullException(nameof(dailyObservation));
        OwnerSnapshot = ownerSnapshot ?? throw new ArgumentNullException(nameof(ownerSnapshot));
    }
}
internal sealed class ConnectedWorldObservationEnvelope
{
    internal ConnectedWorldAtlasObservation Observation { get; }
    internal string RunId { get; }
    internal long ObservationIndex { get; }
    internal string PreviousDigest { get; }
    internal string BuildDigest { get; }

    internal ConnectedWorldObservationEnvelope(
        ConnectedWorldAtlasObservation observation,
        string runId,
        long observationIndex,
        string previousDigest,
        string buildDigest)
    {
        Observation = observation;
        RunId = runId;
        ObservationIndex = observationIndex;
        PreviousDigest = previousDigest;
        BuildDigest = buildDigest;
    }
}

/// <summary>Closed Connected World v1 observation profile; legacy Daily-v1 encoding is untouched.</summary>
internal static class ConnectedWorldObservationV1Encoder
{
    internal const string Profile = "atlas.connected-world/v1";
    internal const string CompositionProfile = "ConnectedWorld-Daily-NoSave-v1";
    internal const int MaximumArtifactBytes = 4 * 1024 * 1024;

    internal static bool TryEncode(
        ConnectedWorldObservationEnvelope envelope,
        out byte[] bytes,
        out string diagnostic)
    {
        bytes = null;
        diagnostic = "CONNECTED_WORLD_OBSERVATION_INVALID";
        if (envelope?.Observation?.DailyObservation == null || !TryValidate(envelope)) return false;

        try
        {
            ConnectedWorldAtlasObservation connected = envelope.Observation;
            DailyV1AtlasObservation daily = connected.DailyObservation;
            using (MemoryStream stream = new MemoryStream())
            {
                using (Utf8JsonWriter writer = new Utf8JsonWriter(stream,
                    new JsonWriterOptions { Encoder = JavaScriptEncoder.Default, Indented = false }))
                {
                    writer.WriteStartObject();
                    writer.WriteString("schema", DailyV1ObservationEnvelope.Schema);
                    writer.WriteNumber("version", 1);
                    writer.WriteString("profile", Profile);
                    writer.WriteString("sourceKind", "core");
                    writer.WriteString("worldId", daily.WorldId);
                    writer.WriteString("runId", envelope.RunId);
                    writer.WriteString("observationIndex", envelope.ObservationIndex.ToString(CultureInfo.InvariantCulture));
                    if (envelope.PreviousDigest == null) writer.WriteNull("previousDigest");
                    else writer.WriteString("previousDigest", envelope.PreviousDigest);

                    writer.WriteStartObject("boundary");
                    writer.WriteString("absoluteDay", daily.AbsoluteDay.ToString(CultureInfo.InvariantCulture));
                    writer.WriteString("completedSequence", daily.CompletedSequence.ToString(CultureInfo.InvariantCulture));
                    writer.WriteEndObject();

                    writer.WriteStartObject("producer");
                    writer.WriteString("id", "simulation.lab");
                    writer.WriteNumber("version", 1);
                    writer.WriteString("build", envelope.BuildDigest);
                    writer.WriteString("scenarioId", "connected-world-city-ruin");
                    writer.WriteString("scenarioRevision", "1");
                    writer.WriteString("compositionProfile", CompositionProfile);
                    writer.WriteString("effectiveInputFingerprint", daily.EffectiveInputFingerprint);
                    writer.WriteEndObject();

                    writer.WriteStartObject("capabilities");
                    WriteGeography(writer, daily);
                    WriteCities(writer, daily, connected);
                    WriteExplorableSites(writer, connected);
                    writer.WriteEndObject();
                    writer.WriteEndObject();
                    writer.Flush();
                }

                stream.WriteByte((byte)'\n');
                if (stream.Length == 0 || stream.Length > MaximumArtifactBytes)
                {
                    diagnostic = "CONNECTED_WORLD_ARTIFACT_TOO_LARGE";
                    return false;
                }
                bytes = stream.ToArray();
                diagnostic = "NONE";
                return true;
            }
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is InvalidOperationException || exception is OverflowException
            || exception is JsonException || exception is EncoderFallbackException)
        {
            diagnostic = "CONNECTED_WORLD_ENCODING_FAILED";
            return false;
        }
    }

    private static bool TryValidate(ConnectedWorldObservationEnvelope envelope)
    {
        if (envelope == null || envelope.Observation == null
            || envelope.Observation.DailyObservation == null
            || envelope.ObservationIndex < 0
            || !IsPrefixedGuid(envelope.RunId, "run:")
            || !DailyV1ObservationV1Encoder.IsLowerHexDigest(envelope.BuildDigest)
            || (envelope.ObservationIndex == 0
                ? envelope.PreviousDigest != null
                : !DailyV1ObservationV1Encoder.IsLowerHexDigest(envelope.PreviousDigest)))
            return false;

        ConnectedWorldAtlasObservation connected = envelope.Observation;
        DailyV1AtlasObservation daily = connected.DailyObservation;
        var dailyEnvelope = new DailyV1ObservationEnvelope(
            daily, envelope.RunId, envelope.ObservationIndex,
            envelope.PreviousDigest, envelope.BuildDigest);
        if (!DailyV1ObservationV1Encoder.TryEncode(dailyEnvelope, out _, out _)) return false;

        if (!IsIdentifier(connected.CityRuntimeId)
            || !IsIdentifier(connected.CityLocationId)
            || !IsIdentifier(connected.SiteRuntimeId)
            || !IsIdentifier(connected.SiteLocationId)
            || string.Equals(connected.CityLocationId, connected.SiteLocationId, StringComparison.Ordinal)
            || !IsIdentifier(connected.SiteInstanceId)
            || !IsIdentifier(connected.SiteDefinitionId)
            || !IsTopologyStamp(connected.TopologyStamp))
            return false;

        if (daily.Locations == null || daily.Cities == null) return false;

        bool cityLocationFound = false;
        bool siteLocationFound = false;
        foreach (DailyV1AtlasLocationObservation location in daily.Locations)
        {
            if (string.Equals(location.LocationId, connected.CityLocationId, StringComparison.Ordinal)) cityLocationFound = true;
            if (string.Equals(location.LocationId, connected.SiteLocationId, StringComparison.Ordinal)) siteLocationFound = true;
        }
        if (!cityLocationFound || !siteLocationFound) return false;

        bool boundCityFound = false;
        HashSet<string> cityIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (DailyV1AtlasCityObservation city in daily.Cities)
        {
            if (city == null || !cityIds.Add(city.CityId)) return false;
            if (string.Equals(city.CityId, connected.CityRuntimeId, StringComparison.Ordinal))
            {
                if (!string.Equals(city.P8LocationId, connected.CityLocationId, StringComparison.Ordinal))
                    return false;
                boundCityFound = true;
            }
        }
        if (!boundCityFound) return false;

        return true;
    }

    private static void WriteGeography(Utf8JsonWriter writer, DailyV1AtlasObservation observation)
    {
        writer.WriteStartObject("geography/v1");
        writer.WriteString("scope", "registered-geography");
        writer.WriteString("coverage", "complete");
        writer.WriteStartObject("sourceStamp");
        writer.WriteString("spatialRevision", observation.SpatialRevision.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndObject();
        writer.WriteStartArray("hexes");
        List<DailyV1AtlasHexObservation> hexes = new List<DailyV1AtlasHexObservation>(observation.Hexes);
        hexes.Sort((left, right) => StringComparer.Ordinal.Compare(left.HexId, right.HexId));
        foreach (DailyV1AtlasHexObservation hex in hexes)
        {
            writer.WriteStartObject();
            writer.WriteString("hexId", hex.HexId);
            if (hex.Q.HasValue) writer.WriteNumber("q", hex.Q.Value); else writer.WriteNull("q");
            if (hex.R.HasValue) writer.WriteNumber("r", hex.R.Value); else writer.WriteNull("r");
            if (hex.TerrainId == null) writer.WriteNull("terrainId"); else writer.WriteString("terrainId", hex.TerrainId);
            if (hex.TerrainRevision == null) writer.WriteNull("terrainRevision"); else writer.WriteString("terrainRevision", hex.TerrainRevision);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteStartArray("locations");
        List<DailyV1AtlasLocationObservation> locations = new List<DailyV1AtlasLocationObservation>(observation.Locations);
        locations.Sort((left, right) => StringComparer.Ordinal.Compare(left.LocationId, right.LocationId));
        foreach (DailyV1AtlasLocationObservation location in locations)
        {
            writer.WriteStartObject();
            writer.WriteString("locationId", location.LocationId);
            writer.WriteString("anchorHexId", location.AnchorHexId);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteCities(
        Utf8JsonWriter writer, DailyV1AtlasObservation observation, ConnectedWorldAtlasObservation connected)
    {
        writer.WriteStartObject("cities/v1");
        writer.WriteString("scope", "world-city-roster");
        writer.WriteString("coverage", "complete");
        writer.WriteStartObject("sourceStamp");
        writer.WriteString("identityIndexRevision", observation.IdentityIndexRevision.ToString(CultureInfo.InvariantCulture));
        writer.WriteString("anchorRevision", observation.AnchorRevision.ToString(CultureInfo.InvariantCulture));
        writer.WriteEndObject();
        writer.WriteString("bindingCoverage", "complete");
        writer.WriteStartArray("rows");
        List<DailyV1AtlasCityObservation> cities = new List<DailyV1AtlasCityObservation>(observation.Cities);
        cities.Sort((left, right) => StringComparer.Ordinal.Compare(left.CityId, right.CityId));
        foreach (DailyV1AtlasCityObservation city in cities)
        {
            writer.WriteStartObject();
            writer.WriteString("cityId", city.CityId);
            if (city.Label == null) writer.WriteNull("label"); else writer.WriteString("label", city.Label);
            string locationId = city.P8LocationId;
            if (locationId == null) writer.WriteNull("p8LocationId"); else writer.WriteString("p8LocationId", locationId);
            writer.WriteEndObject();
        }
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static void WriteExplorableSites(
        Utf8JsonWriter writer, ConnectedWorldAtlasObservation connected)
    {
        writer.WriteStartObject("explorable-sites/v1");
        writer.WriteString("scope", "world-site-roster");
        writer.WriteString("coverage", "complete");
        writer.WriteStartArray("rows");
        writer.WriteStartObject();
        writer.WriteString("siteInstanceId", connected.SiteInstanceId);
        writer.WriteString("definitionId", connected.SiteDefinitionId);
        writer.WriteString("p8LocationId", connected.SiteLocationId);
        writer.WriteString("topologyStamp", connected.TopologyStamp);

        writer.WriteEndObject();
        writer.WriteEndArray();
        writer.WriteEndObject();
    }

    private static bool IsIdentifier(string value) => IsText(value)
        && value[0] != '/' && value[0] != '\\'
        && !(value.Length >= 2 && value[1] == ':' && char.IsLetter(value[0]));

    private static bool IsText(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 512) return false;
        for (int index = 0; index < value.Length; index++)
        {
            char current = value[index];
            if (char.IsControl(current)) return false;
            if (char.IsHighSurrogate(current))
            {
                if (index + 1 >= value.Length || !char.IsLowSurrogate(value[index + 1])) return false;
                index++;
            }
            else if (char.IsLowSurrogate(current)) return false;
        }
        return true;
    }

    private static bool IsPrefixedGuid(string value, string prefix)
    {
        if (value == null || value.Length != prefix.Length + 32
            || !value.StartsWith(prefix, StringComparison.Ordinal)) return false;
        string digits = value.Substring(prefix.Length);
        if (!Guid.TryParseExact(digits, "N", out Guid parsed) || parsed == Guid.Empty) return false;
        foreach (char current in digits)
            if (!((current >= '0' && current <= '9') || (current >= 'a' && current <= 'f'))) return false;
        return true;
    }

    private static bool IsTopologyStamp(string value) =>
        value != null
        && value.StartsWith("sha256:", StringComparison.Ordinal)
        && DailyV1ObservationV1Encoder.IsLowerHexDigest(value.Substring("sha256:".Length));
}
