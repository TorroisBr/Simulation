using WorldAtlas.Desktop.ViewModels;
using WorldAtlas.Desktop.Settings;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Parsing;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class CoreObservationPresentationTests
{
    [Test]
    public async Task SelectedWorldTitleUsesTheCurrentObservationSource()
    {
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory,
            new UiScalePreferenceStore(Path.Combine(TestContext.CurrentContext.WorkDirectory, "scale-world-title.json")));
        viewModel.SetNavigationKind(AtlasEntityKind.World);

        Assert.That(viewModel.SelectedEntityTitle, Is.EqualTo("Demo World"));

        var observationPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"world-title-core-{Guid.NewGuid():N}.atlas-observation.json");
        await File.WriteAllBytesAsync(observationPath, CoreObservationFixture.Create());

        try
        {
            Assert.That(await viewModel.LoadObservationFileAsync(observationPath), Is.True);
            Assert.That(viewModel.WorldHeaderTitle, Is.EqualTo("Recorded World"));
            Assert.That(viewModel.SelectedEntityTitle, Is.EqualTo("Recorded World"));
        }
        finally
        {
            File.Delete(observationPath);
        }
    }

    [Test]
    public void PopulationComparisonRowUsesTheChangedCityAndAggregateCapability()
    {
        var reader = new ObservationFileReader();
        var cityIds = new[] { "city-1", "city-2" };
        var before = reader.Read(CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            cityId: "city-1",
            cityIds: cityIds,
            populationRows:
            [
                new CityPopulationRow("city-1", 0, "1"),
                new CityPopulationRow("city-2", 40, "1")
            ]));
        var after = reader.Read(CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            cityId: "city-1",
            cityIds: cityIds,
            index: 1,
            previousDigest: before.RawDigest,
            day: 2,
            sequence: 2,
            populationRows:
            [
                new CityPopulationRow("city-1", 0, "2"),
                new CityPopulationRow("city-2", 43, "2")
            ]));
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var preferencePath = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"population-scale-{Guid.NewGuid():N}.json");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory, new UiScalePreferenceStore(preferencePath));
        viewModel.BeforeChoice = new ObservationChoice("Before", before);
        viewModel.AfterChoice = new ObservationChoice("After", after);

        var row = viewModel.ComparisonRows.Single();
        Assert.That(row.Label, Is.EqualTo("Observed difference · City city-2 — population aggregate"));
        Assert.That(row.BeforeText, Is.EqualTo("Day 1 = 40"));
        Assert.That(row.AfterText, Is.EqualTo("Day 2 = 43"));
        Assert.That(row.DeltaText, Is.EqualTo("+3"));
        Assert.That(row.TargetEntity, Is.EqualTo(new AtlasEntityKey(AtlasEntityKind.City, "city-2")));
        Assert.That(viewModel.ComparisonScope, Does.Contain("complete City population roster"));

        viewModel.SelectComparisonEntity(row);
        Assert.That(viewModel.SelectedEntityIdentity, Does.EndWith("· city · city-2"));
    }

    [TestCase(41, "4", "population value")]
    [TestCase(40, "5", "population revision")]
    public async Task RejectsConflictingPopulationForSameCompletedCutWithoutChangingActiveView(
        int conflictingPopulation, string conflictingRevision, string conflictKind)
    {
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory,
            new UiScalePreferenceStore(Path.Combine(TestContext.CurrentContext.WorkDirectory, $"population-conflict-{Guid.NewGuid():N}.json")));
        var firstPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"population-first-{Guid.NewGuid():N}.atlas-observation.json");
        var conflictingPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"population-conflict-{Guid.NewGuid():N}.atlas-observation.json");
        var firstBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var conflictingBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: conflictingPopulation,
            populationRevision: conflictingRevision);
        await File.WriteAllBytesAsync(firstPath, firstBytes);
        await File.WriteAllBytesAsync(conflictingPath, conflictingBytes);

        try
        {
            Assert.That(await viewModel.LoadObservationFileAsync(firstPath), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            var activeDigest = viewModel.CurrentObservation.RawDigest;
            var activeChoiceCount = viewModel.ObservationChoices.Count;
            var activePopulation = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");

            Assert.That(await viewModel.LoadObservationFileAsync(conflictingPath), Is.False,
                $"A repeated completed cut with a conflicting {conflictKind} must reject before replacing the active view.");
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(activeDigest));
            Assert.That(viewModel.ObservationChoices, Has.Count.EqualTo(activeChoiceCount));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate"), Is.EqualTo(activePopulation));
            Assert.That(viewModel.StatusMessage, Does.Contain("conflicting population"));
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(conflictingPath);
        }
    }

    [Test]
    public async Task OpensAdjacentCoreFilesAsARecordedComparisonAndKeepsDemoLabels()
    {
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory,
            new UiScalePreferenceStore(Path.Combine(TestContext.CurrentContext.WorkDirectory, "scale.json")));
        Assert.That(viewModel.WorldHeaderTitle, Is.EqualTo("Demo World"));
        Assert.That(viewModel.SourceBadgeLabel, Is.EqualTo("DEMO DATA"));

        var beforeBytes = CoreObservationFixture.Create(quantity: 450, marketRevision: "4");
        var before = new WorldAtlas.Observations.Parsing.ObservationFileReader().Read(beforeBytes);
        var afterBytes = CoreObservationFixture.Create(index: 1, previousDigest: before.RawDigest,
            day: 2, sequence: 2, quantity: 480, marketRevision: "5");
        var firstPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "core-day-1.atlas-observation.json");
        var secondPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "core-day-2.atlas-observation.json");
        await File.WriteAllBytesAsync(firstPath, beforeBytes);
        await File.WriteAllBytesAsync(secondPath, afterBytes);

        try
        {
            Assert.That(await viewModel.LoadObservationFileAsync(firstPath), Is.True);
            Assert.That(viewModel.BeforeChoice.Observation.SourceKind, Is.EqualTo(ObservationSourceKind.Core));
            Assert.That(viewModel.AfterChoice.Observation.RawDigest, Is.EqualTo(viewModel.BeforeChoice.Observation.RawDigest));
            Assert.That(await viewModel.LoadObservationFileAsync(secondPath), Is.True);

            Assert.That(viewModel.BeforeChoice.Observation.RawDigest, Is.EqualTo(before.RawDigest));
            Assert.That(viewModel.AfterChoice.Observation.RawDigest,
                Is.EqualTo(new WorldAtlas.Observations.Parsing.ObservationFileReader().Read(afterBytes).RawDigest));
            Assert.That(viewModel.WorldHeaderTitle, Is.EqualTo("Recorded World"));
            Assert.That(viewModel.SourceBadgeLabel, Is.EqualTo("CORE FORMAT"));
            Assert.That(viewModel.ComparisonHeadline, Is.EqualTo("1 observed difference"));
            Assert.That(viewModel.ComparisonRows.Single().Label, Does.StartWith("Observed difference"));
            Assert.That(viewModel.ComparisonRows.Single().DeltaText, Is.EqualTo("+30"));
            Assert.That(viewModel.ComparisonRows.Single().DeltaLabel, Is.EqualTo("OBSERVED DELTA"));
            Assert.That(viewModel.ComparisonSummary, Does.Contain("Market revision 4 → 5"));

            viewModel.BeforeChoice = viewModel.ObservationChoices[0];
            viewModel.AfterChoice = viewModel.ObservationChoices[1];
            Assert.That(await viewModel.LoadObservationFileAsync(secondPath), Is.True);
            Assert.That(viewModel.ObservationChoices, Has.Count.EqualTo(4));
            Assert.That(viewModel.BeforeChoice.Observation.RawDigest, Is.EqualTo(before.RawDigest));
            Assert.That(viewModel.AfterChoice.Observation.RawDigest,
                Is.EqualTo(new WorldAtlas.Observations.Parsing.ObservationFileReader().Read(afterBytes).RawDigest));
            Assert.That(viewModel.ComparisonHeadline, Is.EqualTo("1 observed difference"));
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(secondPath);
        }
    }

    [Test]
    public async Task PresentsCoreRowPresenceChangeWithoutNumericDelta()
    {
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory,
            new UiScalePreferenceStore(Path.Combine(TestContext.CurrentContext.WorkDirectory, "scale-presence.json")));
        var beforeBytes = CoreObservationFixture.Create(quantity: 0);
        var before = new WorldAtlas.Observations.Parsing.ObservationFileReader().Read(beforeBytes);
        var afterBytes = CoreObservationFixture.Create(index: 1, previousDigest: before.RawDigest,
            day: 2, sequence: 2, includeStockRow: false, marketRevision: "2");
        var firstPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "core-present.atlas-observation.json");
        var secondPath = Path.Combine(TestContext.CurrentContext.WorkDirectory, "core-absent.atlas-observation.json");
        await File.WriteAllBytesAsync(firstPath, beforeBytes);
        await File.WriteAllBytesAsync(secondPath, afterBytes);

        try
        {
            Assert.That(await viewModel.LoadObservationFileAsync(firstPath), Is.True);
            Assert.That(await viewModel.LoadObservationFileAsync(secondPath), Is.True);
            Assert.That(viewModel.ComparisonRows.Single().DeltaText, Is.EqualTo("No delta"));
            Assert.That(viewModel.ComparisonRows.Single().DeltaLabel, Is.EqualTo("NO DELTA INFERRED"));
            Assert.That(viewModel.ComparisonRows.Single().AvailabilityText,
                Does.Contain("row presence: present → absent"));
            Assert.That(viewModel.ComparisonSummary,
                Does.Contain("no numeric delta was inferred"));
        }
        finally
        {
            File.Delete(firstPath);
            File.Delete(secondPath);
        }
    }

    [Test]
    public void InspectorSelectionRetainsItsWorldIdentityAcrossCutsAndResetsWhenWorldChanges()
    {
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory,
            new UiScalePreferenceStore(Path.Combine(TestContext.CurrentContext.WorkDirectory, "scale-world-selection.json")));
        viewModel.SetNavigationKind(AtlasEntityKind.City);
        viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-2"));

        var worldId = viewModel.CurrentObservation.WorldId;
        Assert.That(viewModel.SelectedEntityIdentity, Is.EqualTo($"{worldId} · city · city-2"));

        viewModel.BeforeChoice = viewModel.ObservationChoices[1];
        Assert.That(viewModel.SelectedEntityIdentity, Is.EqualTo($"{worldId} · city · city-2"));

        var otherWorld = viewModel.CurrentObservation with { WorldId = "demo:other-world" };
        viewModel.BeforeChoice = new ObservationChoice("Other world", otherWorld);
        Assert.That(viewModel.SelectedEntityIdentity, Is.EqualTo("demo:other-world · city · city-1"));
    }

    [Test]
    public async Task ReopeningAnIsolatedCoreCutDoesNotClaimAnAdjacentCutWasSelected()
    {
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemo(fixtureDirectory,
            new UiScalePreferenceStore(Path.Combine(TestContext.CurrentContext.WorkDirectory, "scale-isolated-core.json")));
        var observationPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"isolated-core-{Guid.NewGuid():N}.atlas-observation.json");
        await File.WriteAllBytesAsync(observationPath, CoreObservationFixture.Create());

        try
        {
            Assert.That(await viewModel.LoadObservationFileAsync(observationPath), Is.True);
            var loadedChoiceCount = viewModel.ObservationChoices.Count;

            Assert.That(await viewModel.LoadObservationFileAsync(observationPath), Is.True);

            Assert.That(viewModel.ObservationChoices, Has.Count.EqualTo(loadedChoiceCount));
            Assert.That(viewModel.BeforeChoice.Observation.RawDigest,
                Is.EqualTo(viewModel.AfterChoice.Observation.RawDigest));
            Assert.That(viewModel.StatusMessage, Does.Contain("no adjacent recorded cut is loaded"));
            Assert.That(viewModel.StatusMessage, Does.Not.Contain("its adjacent recorded cut"));
        }
        finally
        {
            File.Delete(observationPath);
        }
    }
}
