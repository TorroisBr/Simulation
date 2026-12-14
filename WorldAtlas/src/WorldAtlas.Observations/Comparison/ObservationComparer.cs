using System.Collections.Immutable;
using WorldAtlas.Observations.Models;

namespace WorldAtlas.Observations.Comparison;

public enum ComparisonKind
{
    ObservedValueDifference
}

public enum ObservationMetric
{
    CityMarketStock,
    CityPopulation
}

public sealed record ObservationDifference(
    string Key,
    string Label,
    FactValue Before,
    FactValue After,
    ComparisonKind Kind,
    ObservationMetric Metric,
    string CityId);

public sealed record ObservationComparison(
    bool IsComparable,
    string Summary,
    ObservationBoundary? BeforeBoundary,
    ObservationBoundary? AfterBoundary,
    string? ScopeDescription,
    ImmutableArray<ObservationDifference> Differences)
{
    public static ObservationComparison Rejected(string reason, ObservationDocument before, ObservationDocument after) =>
        new(false, reason, before.Boundary, after.Boundary, null, ImmutableArray<ObservationDifference>.Empty);
}

public sealed class ObservationComparer
{
    public ObservationComparison Compare(ObservationDocument before, ObservationDocument after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);

        var rejection = CompatibilityFailure(before, after);
        if (rejection is not null)
        {
            return ObservationComparison.Rejected(rejection, before, after);
        }

        var cityId = before.CityMarketStock.Scope.CityId;
        var itemId = before.CityMarketStock.Scope.ItemDefinitionId;
        var beforeFact = StockFact(before, cityId, itemId);
        var afterFact = StockFact(after, cityId, itemId);
        var differenceBuilder = ImmutableArray.CreateBuilder<ObservationDifference>();
        if (!EqualityComparer<object?>.Default.Equals(beforeFact.Value, afterFact.Value) ||
            beforeFact.Availability != afterFact.Availability)
        {
            differenceBuilder.Add(new ObservationDifference(
                $"city-market-stock/v1:{cityId}:{itemId}",
                $"{itemId} stock at {cityId}",
                beforeFact,
                afterFact,
                ComparisonKind.ObservedValueDifference,
                ObservationMetric.CityMarketStock,
                cityId));
        }

        if (before.CityPopulation is not null && after.CityPopulation is not null)
        {
            foreach (var beforeRow in before.CityPopulation.Rows)
            {
                var afterRow = after.CityPopulation.Rows.Single(row =>
                    StringComparer.Ordinal.Equals(row.CityId, beforeRow.CityId));
                if (beforeRow.Population != afterRow.Population)
                {
                    differenceBuilder.Add(new ObservationDifference(
                        $"city-population/v1:{beforeRow.CityId}",
                        $"Population aggregate at {beforeRow.CityId}",
                        new FactValue("Population aggregate", beforeRow.Population, FactAvailability.Known),
                        new FactValue("Population aggregate", afterRow.Population, FactAvailability.Known),
                        ComparisonKind.ObservedValueDifference,
                        ObservationMetric.CityPopulation,
                        beforeRow.CityId));
                }
            }
        }

        var differences = differenceBuilder.ToImmutable();

        var boundaryText = $"Day {before.Boundary.AbsoluteDay}, sequence {before.Boundary.CompletedSequence} → " +
                           $"Day {after.Boundary.AbsoluteDay}, sequence {after.Boundary.CompletedSequence}";
        var summary = before.SourceKind == ObservationSourceKind.Demo
            ? differences.IsEmpty ? "No stock value difference was observed." : "Observed value difference; causal events are not covered."
            : CoreSummary(before, after, beforeFact, afterFact, differences.IsEmpty);
        var scopeDescription = before.Profile == ObservationProfileNames.DailyMapStockAndPopulation
            ? $"City {cityId} · item {itemId}; complete City population roster"
            : $"City {cityId} · item {itemId}";
        return new ObservationComparison(
            true,
            $"{summary} {boundaryText}.",
            before.Boundary,
            after.Boundary,
            scopeDescription,
            differences);
    }

    private static string? CompatibilityFailure(ObservationDocument before, ObservationDocument after)
    {
        if (before.SourceKind != after.SourceKind || before.Profile != after.Profile)
        {
            return "These observations have different source kinds or profiles.";
        }

        if (before.SourceKind == ObservationSourceKind.Demo && before.Profile != "atlas.demo/v1")
        {
            return "The Demo source kind does not use the explicitly supported Demo profile.";
        }

        if (before.SourceKind == ObservationSourceKind.Core && before.Profile is not
            (ObservationProfileNames.DailyMapAndStock or ObservationProfileNames.DailyMapStockAndPopulation))
        {
            return "The Core source kind does not use an explicitly supported Atlas observation profile.";
        }

        var populationProfile = before.Profile == ObservationProfileNames.DailyMapStockAndPopulation;
        if (populationProfile != (before.CityPopulation is not null) || populationProfile != (after.CityPopulation is not null))
        {
            return "City population capability presence does not match the selected observation profile.";
        }

        if (populationProfile &&
            (!before.CityPopulation!.Rows.Select(row => row.CityId).ToHashSet(StringComparer.Ordinal)
                 .SetEquals(before.Cities.Rows.Select(city => city.CityId)) ||
             !after.CityPopulation!.Rows.Select(row => row.CityId).ToHashSet(StringComparer.Ordinal)
                 .SetEquals(after.Cities.Rows.Select(city => city.CityId))))
        {
            return "City population rows do not match the complete City roster.";
        }

        if (populationProfile &&
            !before.CityPopulation!.Rows.Select(row => row.CityId).ToHashSet(StringComparer.Ordinal)
                .SetEquals(after.CityPopulation!.Rows.Select(row => row.CityId)))
        {
            return "These population observations do not cover the same City roster.";
        }

        if (!StringComparer.Ordinal.Equals(before.WorldId, after.WorldId) ||
            !StringComparer.Ordinal.Equals(before.RunId, after.RunId))
        {
            return "These observations are from different worlds or runs.";
        }

        if (!StringComparer.Ordinal.Equals(before.Schema, after.Schema) || before.Version != after.Version ||
            before.Producer != after.Producer)
        {
            return "These observations have different schema or producer identities.";
        }

        if (!StringComparer.Ordinal.Equals(before.Geography.Scope, after.Geography.Scope) ||
            !StringComparer.Ordinal.Equals(before.Cities.Scope, after.Cities.Scope) ||
            before.CityMarketStock.Scope != after.CityMarketStock.Scope)
        {
            return "These observations cover different named capability scopes.";
        }

        if (before.Geography.Coverage != after.Geography.Coverage || before.Cities.Coverage != after.Cities.Coverage ||
            before.Cities.BindingCoverage != after.Cities.BindingCoverage ||
            before.CityMarketStock.Coverage != after.CityMarketStock.Coverage ||
            before.CityPopulation?.Coverage != after.CityPopulation?.Coverage ||
            before.CityPopulation?.Scope != after.CityPopulation?.Scope)
        {
            return "These observations declare different capability coverage.";
        }

        if (before.ObservationIndex == long.MaxValue || after.ObservationIndex != before.ObservationIndex + 1)
        {
            return "The observations are not adjacent in the recorded run.";
        }

        if (!StringComparer.Ordinal.Equals(after.PreviousDigest, before.RawDigest))
        {
            return "The later observation does not name the exact bytes of the earlier file as its predecessor.";
        }

        if (after.Boundary.AbsoluteDay <= before.Boundary.AbsoluteDay ||
            after.Boundary.CompletedSequence <= before.Boundary.CompletedSequence)
        {
            return "The later observation does not have a strictly increasing completed boundary.";
        }

        if (populationProfile &&
            (before.Boundary.AbsoluteDay == long.MaxValue ||
             after.Boundary.AbsoluteDay != before.Boundary.AbsoluteDay + 1 ||
             before.Boundary.CompletedSequence == long.MaxValue ||
             after.Boundary.CompletedSequence != before.Boundary.CompletedSequence + 1))
        {
            return "Population observations are not adjacent completed cuts.";
        }

        return null;
    }

    private static FactValue StockFact(ObservationDocument observation, string cityId, string itemId)
    {
        if (!StringComparer.Ordinal.Equals(observation.CityMarketStock.Scope.CityId, cityId) ||
            !StringComparer.Ordinal.Equals(observation.CityMarketStock.Scope.ItemDefinitionId, itemId) ||
            observation.CityMarketStock.Coverage != CapabilityCoverage.Complete)
        {
            return new FactValue("Quantity", null, FactAvailability.NotCovered);
        }

        return observation.TryGetStock(cityId, itemId, out var row)
            ? new FactValue("Quantity", row!.Quantity, FactAvailability.Known)
            : new FactValue("Quantity", null, FactAvailability.Unknown, "No row in complete scope; this does not mean zero.");
    }

    private static string CoreSummary(ObservationDocument before, ObservationDocument after, FactValue beforeFact,
        FactValue afterFact, bool noDifference)
    {
        var observation = noDifference
            ? "No observed difference was found in the scoped values."
            : beforeFact.Availability != afterFact.Availability
                ? $"Observed difference: scoped stock row presence changed from {Presence(beforeFact)} to {Presence(afterFact)}; no numeric delta was inferred."
                : "Observed difference in one or more scoped values; causal events are not covered.";
        var marketRevisionBefore = before.CityMarketStock.SourceStamp?.GetRevision("marketRevision") ?? "unavailable";
        var marketRevisionAfter = after.CityMarketStock.SourceStamp?.GetRevision("marketRevision") ?? "unavailable";
        return $"{observation} Day {before.Boundary.AbsoluteDay}, sequence {before.Boundary.CompletedSequence} → " +
               $"Day {after.Boundary.AbsoluteDay}, sequence {after.Boundary.CompletedSequence}. " +
               $"Market revision {marketRevisionBefore} → {marketRevisionAfter}.";
    }

    private static string Presence(FactValue fact) => fact.Availability == FactAvailability.Known ? "present" : "absent";
}
