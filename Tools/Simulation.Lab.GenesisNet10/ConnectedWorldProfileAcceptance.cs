using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

/// <summary>
/// Focused, in-process production acceptance for the opt-in Connected World
/// NoSave profile. This is an explicit operator-invoked mode; it creates no
/// child process and writes no report/evidence files.
/// </summary>
internal static class ConnectedWorldProfileAcceptance
{
    internal const string Mode = "--acceptance-connected-world-v1";

    internal static bool IsInvocation(string[] args) =>
        args != null && args.Length > 0
        && string.Equals(args[0], Mode, StringComparison.Ordinal);

    internal static int Run(string[] args, TextWriter output, TextWriter errors)
    {
        output = output ?? TextWriter.Null;
        errors = errors ?? TextWriter.Null;
        if (args == null || args.Length != 4 || !IsInvocation(args)
            || string.IsNullOrWhiteSpace(args[1]) || !Path.IsPathRooted(args[1])
            || !TryParseExpectedParentIdentity(
                args, out uint expectedParentVolumeSerial,
                out ulong expectedParentFileIndex))
            return Fail(errors, "arguments");

        if (!RejectsWrongParentIdentity(
                args[1], expectedParentVolumeSerial ^ 1U, expectedParentFileIndex)
            || !RejectsWrongParentIdentity(
                args[1], expectedParentVolumeSerial, expectedParentFileIndex ^ 1UL))
            return Fail(errors, "wrong-parent-identity-guard");

        if (!DailyV1NoSaveGenesisRuntimeIdentity.TryCapture(
                typeof(Program), typeof(DailyV1StdioChildHost),
                typeof(DailyV1ObservationV1Encoder),
                out DailyV1NoSaveGenesisRuntimeIdentity identity)
            || identity == null)
            return Fail(errors, "runtime-identity");

        if (!TryRunConnectedSequence(
                args[1], expectedParentVolumeSerial, expectedParentFileIndex, identity,
                out Sequence first, out string firstFailure))
            return Fail(errors, "connected-sequence-1-" + firstFailure);
        if (!TryRunConnectedSequence(
                args[1], expectedParentVolumeSerial, expectedParentFileIndex, identity,
                out Sequence second, out string secondFailure))
            return Fail(errors, "connected-sequence-2-" + secondFailure);
        if (!SequencesMatch(first, second))
            return Fail(errors, "determinism");
        if (!TryRunLegacyCompatibility(
                args[1], expectedParentVolumeSerial, expectedParentFileIndex,
                identity, out string legacyFailure))
            return Fail(errors, "legacy-compatibility-" + legacyFailure);

        output.WriteLine("CW2_ACCEPTANCE PASS connectedRuns=2 boundariesPerRun=3 legacyDaily=1 childProcesses=0 evidenceFiles=0");
        return 0;
    }

    private static bool RejectsWrongParentIdentity(
        string scratchParent,
        uint expectedVolumeSerial,
        ulong expectedFileIndex)
    {
        DailyV1PrivateScratchRoot unexpectedRoot = null;
        bool rejected =
            !DailyV1PrivateScratchRoot.TryCreateOwned(
                scratchParent, expectedVolumeSerial, expectedFileIndex,
                out unexpectedRoot, out string failure)
            && unexpectedRoot == null
            && string.Equals(
                failure, "temp-parent-identity-mismatch",
                StringComparison.Ordinal);
        if (unexpectedRoot != null)
        {
            bool removed = false;
            try { removed = unexpectedRoot.TryDeleteOwnedEmpty(); }
            catch (Exception) { removed = false; }
            finally { unexpectedRoot.Dispose(); }
            if (!removed) return false;
        }
        return rejected;
    }

    private static bool TryParseExpectedParentIdentity(
        string[] args,
        out uint volumeSerial,
        out ulong fileIndex)
    {
        volumeSerial = 0;
        fileIndex = 0;
        if (args == null || args.Length != 4
            || args[2] == null || args[2].Length != 8
            || args[3] == null || args[3].Length != 16
            || !uint.TryParse(
                args[2], NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out volumeSerial)
            || !ulong.TryParse(
                args[3], NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out fileIndex))
            return false;

        return string.Equals(
                args[2], volumeSerial.ToString("X8", CultureInfo.InvariantCulture),
                StringComparison.Ordinal)
            && string.Equals(
                args[3], fileIndex.ToString("X16", CultureInfo.InvariantCulture),
                StringComparison.Ordinal);
    }

    private static bool TryRunConnectedSequence(
        string scratchParent,
        uint expectedParentVolumeSerial,
        ulong expectedParentFileIndex,
        DailyV1NoSaveGenesisRuntimeIdentity identity,
        out Sequence sequence,
        out string failure)
    {
        sequence = null;
        failure = "scratch-create";
        DailyV1PrivateScratchRoot scratch = null;
        DailyV1NoSaveGenesisRun run = null;
        bool released = false;
        bool successful = false;
        var signatures = new List<string>(3);
        var observations = new List<DailyV1AtlasObservation>(3);
        var connectedObservations = new List<ConnectedWorldAtlasObservation>(3);
        string previousDigest = null;
        const string acceptanceRunId = "run:0123456789abcdef0123456789abcdef";
        try
        {
            if (!DailyV1PrivateScratchRoot.TryCreateOwned(
                    scratchParent, expectedParentVolumeSerial, expectedParentFileIndex,
                    out scratch, out string scratchFailure)
                || scratch == null)
            {
                if (!string.IsNullOrWhiteSpace(scratchFailure))
                    failure = scratchFailure;
                return false;
            }

            failure = "genesis-start";
            if (!DailyV1NoSaveGenesisRun.TryStart(
                    scratch, identity, ConnectedWorldNoSaveGenesisProfile.Exact,
                    out run, out DailyV1NoSaveGenesisStartFailure startFailure)
                || run == null || startFailure != DailyV1NoSaveGenesisStartFailure.None)
                return false;

            failure = "published-rollback-guard";
            ConnectedWorldTopologyRuntime publishedTopology =
                run.Session.GenesisComposition?.ConnectedWorldTopology;
            if (publishedTopology == null || !publishedTopology.IsPublished
                || publishedTopology.TryRollbackUnpublishedGenesis(
                    run.Session.GenesisComposition, out _)
                || !RejectsPublishedExchangeRollback(publishedTopology))
                return false;

            failure = "boundary-validation";
            string expectedWorldId = null;
            string expectedCityRuntimeId = null;
            string expectedSiteRuntimeId = null;
            string expectedTopologyStamp = null;
            for (int day = 1; day <= 3; day++)
            {
                DailyV1LabObservationAdvanceResult result = run.AdvanceAndObserve();
                if (!TryValidateConnectedBoundary(result, day, ref expectedWorldId,
                        ref expectedCityRuntimeId, ref expectedSiteRuntimeId,
                        ref expectedTopologyStamp,
                        out DailyV1AtlasObservation observation,
                        out ConnectedWorldAtlasObservation connected))
                    return false;

                observations.Add(observation);
                connectedObservations.Add(connected);
                signatures.Add(CreateSemanticBoundarySignature(observation, connected));
                failure = "closed-observation-encoding";
                if (!TryEncodeAndValidateBoundary(
                        connected, acceptanceRunId, day - 1L, previousDigest,
                        out byte[] encoded))
                    return false;
                previousDigest = Convert.ToHexString(SHA256.HashData(encoded)).ToLowerInvariant();
            }

            failure = "market-progression";
            if (!TryRequireSameOwnerMarketProgression(
                    observations[0], observations[1],
                    connectedObservations[0].CityRuntimeId,
                    connectedObservations[1].CityRuntimeId))
                return false;

            failure = "coherent-day-3";
            if (observations[2].AbsoluteDay != 3
                || observations[2].CompletedSequence != 3
                || !string.Equals(observations[0].WorldId, observations[2].WorldId, StringComparison.Ordinal))
                return false;

            sequence = new Sequence(signatures);
            failure = "cleanup";
            successful = true;
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is InvalidOperationException || exception is IOException
            || exception is UnauthorizedAccessException || exception is OverflowException
            || exception is SecurityException || exception is NotSupportedException
            || exception is JsonException)
        {
            failure = "runtime-exception";
            return false;
        }
        finally
        {
            try
            {
                run?.Dispose();
            }
            catch (Exception)
            {
                failure = "run-cleanup";
                sequence = null;
            }

            if (scratch != null)
            {
                try
                {
                    released = scratch.TryDeleteOwnedEmpty();
                }
                catch (Exception)
                {
                    released = false;
                }
                scratch.Dispose();
                if (!released)
                {
                    failure = "scratch-cleanup";
                    sequence = null;
                }
            }
        }
        return successful && sequence != null && released;
    }

    private static bool TryRunLegacyCompatibility(
        string scratchParent,
        uint expectedParentVolumeSerial,
        ulong expectedParentFileIndex,
        DailyV1NoSaveGenesisRuntimeIdentity identity,
        out string failure)
    {
        failure = "legacy-selector";
        if (!DailyV1StdioObservationProfileSelector.TrySelect(
                new[] { DailyV1StdioObservationProfileSelector.HostVerb },
                out DailyV1StdioObservationProfile selected)
            || selected != DailyV1StdioObservationProfile.DailyV1)
            return false;

        DailyV1PrivateScratchRoot scratch = null;
        DailyV1NoSaveGenesisRun run = null;
        bool released = false;
        try
        {
            failure = "legacy-scratch-create";
            if (!DailyV1PrivateScratchRoot.TryCreateOwned(
                    scratchParent, expectedParentVolumeSerial, expectedParentFileIndex,
                    out scratch, out _)
                || scratch == null)
                return false;

            failure = "legacy-start";
            if (!DailyV1NoSaveGenesisRun.TryStart(
                    scratch, identity, out run,
                    out DailyV1NoSaveGenesisStartFailure startFailure)
                || run == null || startFailure != DailyV1NoSaveGenesisStartFailure.None)
                return false;

            failure = "legacy-capture";
            DailyV1LabObservationAdvanceResult result = run.AdvanceAndObserve();
            if (result == null
                || result.Disposition != DailyV1LabObservationDisposition.Captured
                || result.Observation == null
                || result.Observation.AbsoluteDay != 1
                || result.Observation.CompletedSequence != 1
                || result.ConnectedWorldSnapshot != null)
                return false;
            failure = "cleanup";
        }
        catch (Exception exception) when (exception is ArgumentException
            || exception is InvalidOperationException || exception is IOException
            || exception is UnauthorizedAccessException || exception is OverflowException
            || exception is SecurityException || exception is NotSupportedException)
        {
            failure = "runtime-exception";
            return false;
        }
        finally
        {
            try
            {
                run?.Dispose();
            }
            catch (Exception)
            {
                failure = "legacy-run-cleanup";
            }
            if (scratch != null)
            {
                try
                {
                    released = scratch.TryDeleteOwnedEmpty();
                }
                catch (Exception)
                {
                    released = false;
                }
                scratch.Dispose();
                if (!released) failure = "legacy-scratch-cleanup";
            }
        }
        return failure == "cleanup";
    }

    private static bool TryValidateConnectedBoundary(
        DailyV1LabObservationAdvanceResult result,
        int expectedDay,
        ref string expectedWorldId,
        ref string expectedCityRuntimeId,
        ref string expectedSiteRuntimeId,
        ref string expectedTopologyStamp,
        out DailyV1AtlasObservation observation,
        out ConnectedWorldAtlasObservation connected)
    {
        observation = result?.Observation;
        connected = result?.ConnectedWorldSnapshot == null || result.Observation == null
            ? null
            : new ConnectedWorldAtlasObservation(result.Observation, result.ConnectedWorldSnapshot);
        if (result == null || result.Disposition != DailyV1LabObservationDisposition.Captured
            || result.DiagnosticCode != DailyV1LabObservationDiagnosticCode.None
            || observation == null || connected == null
            || !ReferenceEquals(connected.DailyObservation, observation)
            || observation.AbsoluteDay != expectedDay
            || observation.CompletedSequence != expectedDay
            || string.IsNullOrWhiteSpace(observation.WorldId)
            || string.IsNullOrWhiteSpace(observation.EffectiveInputFingerprint)
            || observation.Cities == null || observation.Cities.Count != 2
            || observation.Locations == null
            || !string.Equals(connected.CityLocationId,
                ConnectedWorldNoSaveGenesisProfile.CityP8LocationId, StringComparison.Ordinal)
            || !string.Equals(connected.SiteLocationId,
                ConnectedWorldNoSaveGenesisProfile.RuinLocationId, StringComparison.Ordinal)
            || string.Equals(connected.CityLocationId, connected.SiteLocationId, StringComparison.Ordinal)
            || !string.Equals(connected.SiteDefinitionId,
                ConnectedWorldNoSaveGenesisProfile.RuinDefinitionId, StringComparison.Ordinal)
            || !string.Equals(connected.SiteInstanceId,
                LocalTopologySemanticOwnerReference.CreateP10ALegacySiteInstanceId(
                    ConnectedWorldNoSaveGenesisProfile.RuinDefinitionId), StringComparison.Ordinal)
            || !IsTopologyStamp(connected.TopologyStamp))
            return false;

        if (expectedWorldId == null) expectedWorldId = observation.WorldId;
        else if (!string.Equals(expectedWorldId, observation.WorldId, StringComparison.Ordinal)) return false;
        if (expectedCityRuntimeId == null) expectedCityRuntimeId = connected.CityRuntimeId;
        else if (!string.Equals(expectedCityRuntimeId, connected.CityRuntimeId, StringComparison.Ordinal)) return false;
        if (expectedSiteRuntimeId == null) expectedSiteRuntimeId = connected.SiteRuntimeId;
        else if (!string.Equals(expectedSiteRuntimeId, connected.SiteRuntimeId, StringComparison.Ordinal)) return false;
        if (expectedTopologyStamp == null) expectedTopologyStamp = connected.TopologyStamp;
        else if (!string.Equals(expectedTopologyStamp, connected.TopologyStamp, StringComparison.Ordinal)) return false;

        bool cityFound = false;
        HashSet<string> cityIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (DailyV1AtlasCityObservation city in observation.Cities)
        {
            if (city == null || string.IsNullOrWhiteSpace(city.CityId)
                || string.IsNullOrWhiteSpace(city.Label) || !cityIds.Add(city.CityId))
                return false;
            if (string.Equals(city.CityId, connected.CityRuntimeId, StringComparison.Ordinal))
                cityFound = true;
        }
        bool cityLocationFound = false;
        bool siteLocationFound = false;
        foreach (DailyV1AtlasLocationObservation location in observation.Locations)
        {
            if (location == null) continue;
            if (string.Equals(location.LocationId, connected.CityLocationId, StringComparison.Ordinal))
                cityLocationFound = true;
            if (string.Equals(location.LocationId, connected.SiteLocationId, StringComparison.Ordinal))
                siteLocationFound = true;
        }
        return cityFound && cityLocationFound && siteLocationFound;
    }

    private static bool TryRequireSameOwnerMarketProgression(
        DailyV1AtlasObservation day1,
        DailyV1AtlasObservation day2,
        string connectedCityDay1,
        string connectedCityDay2)
    {
        if (day1 == null || day2 == null
            || day1.MarketStockRows == null || day2.MarketStockRows == null
            || string.IsNullOrWhiteSpace(connectedCityDay1)
            || !string.Equals(connectedCityDay1, connectedCityDay2, StringComparison.Ordinal)
            || !string.Equals(day1.ScopedCityId, day2.ScopedCityId, StringComparison.Ordinal)
            || !string.Equals(day1.ScopedCityId, connectedCityDay1, StringComparison.Ordinal)
            || !string.Equals(day1.ScopedItemDefinitionId, day2.ScopedItemDefinitionId, StringComparison.Ordinal)
            || day1.MarketRevision < 0 || day2.MarketRevision <= day1.MarketRevision)
            return false;

        DailyV1AtlasMarketStockObservation before = day1.MarketStockRows.SingleOrDefault(row =>
            row != null && string.Equals(row.CityId, day1.ScopedCityId, StringComparison.Ordinal)
            && string.Equals(row.ItemDefinitionId, day1.ScopedItemDefinitionId, StringComparison.Ordinal));
        DailyV1AtlasMarketStockObservation after = day2.MarketStockRows.SingleOrDefault(row =>
            row != null && string.Equals(row.CityId, day2.ScopedCityId, StringComparison.Ordinal)
            && string.Equals(row.ItemDefinitionId, day2.ScopedItemDefinitionId, StringComparison.Ordinal));
        return before != null && after != null && before.Quantity != after.Quantity;
    }

    private static bool RejectsPublishedExchangeRollback(ConnectedWorldTopologyRuntime topology)
    {
        try
        {
            topology.RollbackApplicationSessionExchangeMark(new object());
            return false;
        }
        catch (InvalidOperationException)
        {
            return topology.IsPublished;
        }
    }

    private static bool TryEncodeAndValidateBoundary(
        ConnectedWorldAtlasObservation observation,
        string runId,
        long observationIndex,
        string previousDigest,
        out byte[] encoded)
    {
        encoded = null;
        var envelope = new ConnectedWorldObservationEnvelope(
            observation, runId, observationIndex, previousDigest, new string('a', 64));
        if (!ConnectedWorldObservationV1Encoder.TryEncode(
                envelope, out encoded, out _)
            || encoded == null)
            return false;

        using (JsonDocument document = JsonDocument.Parse(encoded))
        {
            JsonElement root = document.RootElement;
            if (root.GetProperty("schema").GetString() != "simulation.lab.observation"
                || root.GetProperty("version").GetInt32() != 1)
                return false;
            JsonElement capabilities = root.GetProperty("capabilities");
            string[] names = new string[capabilities.EnumerateObject().Count()];
            int index = 0;
            foreach (JsonProperty property in capabilities.EnumerateObject())
                names[index++] = property.Name;
            if (!names.SequenceEqual(new[] { "geography/v1", "cities/v1", "explorable-sites/v1" },
                    StringComparer.Ordinal))
                return false;

            JsonElement geography = capabilities.GetProperty("geography/v1");
            if (geography.GetProperty("coverage").GetString() != "complete")
                return false;
            JsonElement geographicLocations = geography.GetProperty("locations");
            if (!geographicLocations.EnumerateArray().Any(location =>
                    location.GetProperty("locationId").GetString() == observation.CityLocationId)
                || !geographicLocations.EnumerateArray().Any(location =>
                    location.GetProperty("locationId").GetString() == observation.SiteLocationId))
                return false;

            JsonElement cityCapability = capabilities.GetProperty("cities/v1");
            if (cityCapability.GetProperty("coverage").GetString() != "complete"
                || cityCapability.GetProperty("bindingCoverage").GetString() != "complete")
                return false;

            JsonElement siteCapability = capabilities.GetProperty("explorable-sites/v1");
            string[] siteCapabilityFields = siteCapability.EnumerateObject()
                .Select(property => property.Name).ToArray();
            if (!siteCapabilityFields.SequenceEqual(
                    new[] { "scope", "coverage", "rows" }, StringComparer.Ordinal)
                || siteCapability.GetProperty("scope").GetString() != "world-site-roster"
                || siteCapability.GetProperty("coverage").GetString() != "complete")
                return false;
            JsonElement rows = siteCapability.GetProperty("rows");
            if (rows.GetArrayLength() != 1) return false;
            JsonElement site = rows[0];
            string[] fields = new string[site.EnumerateObject().Count()];
            index = 0;
            foreach (JsonProperty property in site.EnumerateObject())
                fields[index++] = property.Name;
            if (!fields.SequenceEqual(new[]
                {
                    "siteInstanceId", "definitionId", "p8LocationId", "topologyStamp"
                }, StringComparer.Ordinal)
                || site.TryGetProperty("places", out _)
                || site.TryGetProperty("connections", out _)
                || site.GetProperty("siteInstanceId").GetString() != observation.SiteInstanceId
                || site.GetProperty("definitionId").GetString() != observation.SiteDefinitionId
                || site.GetProperty("p8LocationId").GetString() != observation.SiteLocationId
                || site.GetProperty("topologyStamp").GetString() != observation.TopologyStamp)
                return false;

            JsonElement cityRows = capabilities.GetProperty("cities/v1").GetProperty("rows");
            if (cityRows.GetArrayLength() != observation.DailyObservation.Cities.Count)
                return false;
            JsonElement[] matchingCities = cityRows.EnumerateArray()
                .Where(row => string.Equals(row.GetProperty("cityId").GetString(),
                    observation.CityRuntimeId, StringComparison.Ordinal)).ToArray();
            if (matchingCities.Length != 1
                || matchingCities[0].GetProperty("p8LocationId").GetString() != observation.CityLocationId)
                return false;
        }
        return true;
    }

    private static string CreateSemanticBoundarySignature(
        DailyV1AtlasObservation observation,
        ConnectedWorldAtlasObservation connected)
    {
        var text = new StringBuilder();
        Append(text, observation.AbsoluteDay.ToString(CultureInfo.InvariantCulture));
        Append(text, observation.CompletedSequence.ToString(CultureInfo.InvariantCulture));
        Append(text, observation.EffectiveInputFingerprint);
        Append(text, observation.SpatialRevision.ToString(CultureInfo.InvariantCulture));
        Append(text, observation.IdentityIndexRevision.ToString(CultureInfo.InvariantCulture));
        Append(text, observation.AnchorRevision.ToString(CultureInfo.InvariantCulture));
        Append(text, observation.MarketRevision.ToString(CultureInfo.InvariantCulture));

        Dictionary<string, string> labels = observation.Cities.ToDictionary(
            city => city.CityId, city => city.Label, StringComparer.Ordinal);
        foreach (DailyV1AtlasCityObservation city in observation.Cities
                     .OrderBy(value => value.Label, StringComparer.Ordinal))
        {
            Append(text, city.Label);
            Append(text, city.P8LocationId);
        }
        foreach (DailyV1AtlasMarketStockObservation row in observation.MarketStockRows
                     .OrderBy(value => labels[value.CityId], StringComparer.Ordinal)
                     .ThenBy(value => value.ItemDefinitionId, StringComparer.Ordinal))
        {
            Append(text, labels[row.CityId]);
            Append(text, row.ItemDefinitionId);
            Append(text, row.Quantity.ToString(CultureInfo.InvariantCulture));
        }

        string cityLabel = labels[connected.CityRuntimeId];
        Append(text, cityLabel);
        Append(text, connected.CityLocationId);
        Append(text, connected.SiteInstanceId);
        Append(text, connected.SiteDefinitionId);
        Append(text, connected.SiteLocationId);
        Append(text, connected.TopologyStamp);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString()))).ToLowerInvariant();
    }

    private static bool SequencesMatch(Sequence left, Sequence right) =>
        left != null && right != null && left.BoundarySignatures.Count == 3
        && right.BoundarySignatures.Count == 3
        && left.BoundarySignatures.SequenceEqual(right.BoundarySignatures, StringComparer.Ordinal);

    private static void Append(StringBuilder builder, string value)
    {
        if (value == null)
        {
            builder.Append("-1:");
            return;
        }
        builder.Append(value.Length.ToString(CultureInfo.InvariantCulture))
            .Append(':').Append(value);
    }

    private static int Fail(TextWriter errors, string code)
    {
        errors.WriteLine("CW2_ACCEPTANCE FAIL code=" + code);
        return 1;
    }

    private static bool IsTopologyStamp(string value) => value != null
        && value.StartsWith("sha256:", StringComparison.Ordinal)
        && DailyV1ObservationV1Encoder.IsLowerHexDigest(value.Substring("sha256:".Length));

    private sealed class Sequence
    {
        internal IReadOnlyList<string> BoundarySignatures { get; }
        internal Sequence(IReadOnlyList<string> signatures) => BoundarySignatures = signatures;
    }
}
