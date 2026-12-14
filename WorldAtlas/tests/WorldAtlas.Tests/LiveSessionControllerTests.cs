using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using System.Collections.Concurrent;
using System.Diagnostics;
using WorldAtlas.Desktop.Live;
using WorldAtlas.Desktop.City;
using WorldAtlas.Desktop.ViewModels;
using WorldAtlas.Desktop;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Parsing;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class LiveSessionControllerTests
{
    [AvaloniaTest]
    public async Task LivePanelEnablesOnlyTheActionsAllowedByItsState()
    {
        var (first, second) = CorePair();
        var factory = new FakeHostFactory(first, second);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var window = new MainWindow(viewModel) { Width = 1280, Height = 800 };
        window.Show();
        window.UpdateLayout();

        var start = window.FindControl<Button>("LiveStartButton")!;
        var step = window.FindControl<Button>("LiveStepButton")!;
        var pause = window.FindControl<Button>("LivePauseButton")!;
        var resume = window.FindControl<Button>("LiveResumeButton")!;
        Assert.That(start.IsEnabled, Is.True);
        Assert.That(step.IsEnabled, Is.False);

        Assert.That(await viewModel.Live.StartAsync(), Is.True);
        Assert.That(factory.RequestedProfiles, Is.EqualTo(new[] { LiveObservationProfile.DailyMapAndStock }));
        window.UpdateLayout();
        Assert.That(start.IsEnabled, Is.False);
        Assert.That(step.IsEnabled, Is.True);
        Assert.That(pause.IsEnabled, Is.False);

        Assert.That(viewModel.Live.Resume(), Is.True);
        window.UpdateLayout();
        Assert.That(pause.IsEnabled, Is.True);
        Assert.That(resume.IsEnabled, Is.False);
        Assert.That(await viewModel.Live.PauseAsync(), Is.True);
        window.UpdateLayout();
        Assert.That(step.IsEnabled, Is.True);
        Assert.That(resume.IsEnabled, Is.True);

        Assert.That(await viewModel.Live.StopAsync(), Is.True);
        window.Close();
    }

    [Test]
    public async Task StartAndStepPublishOnlyValidatedAdjacentCoreCutsToAtlas()
    {
        var (first, second) = CorePair();
        var factory = new FakeHostFactory(first, second);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var selectedHex = new WorldAtlas.Observations.Models.AtlasEntityKey(AtlasEntityKind.Hex, "hex-1");
        var captured = new List<ObservationDocument>();
        viewModel.Live.ObservationCaptured += (current, _) => captured.Add(current);

        Assert.That(await viewModel.Live.StartAsync(), Is.True);
        Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Paused));
        Assert.That(viewModel.CurrentObservation.SourceKind, Is.EqualTo(ObservationSourceKind.Core));
        Assert.That(viewModel.CurrentObservation.Boundary.AbsoluteDay, Is.EqualTo(1));

        viewModel.SelectEntity(selectedHex);
        Assert.That(await viewModel.Live.StepAsync(), Is.True);

        Assert.That(viewModel.CurrentObservation.Boundary.AbsoluteDay, Is.EqualTo(2));
        Assert.That(viewModel.CurrentObservation.Boundary.CompletedSequence, Is.EqualTo(2));
        Assert.That(viewModel.SelectedEntityIdentity, Does.EndWith("hex-1"));
        Assert.That(viewModel.ComparisonHeadline, Is.EqualTo("1 observed difference"));
        Assert.That(captured.Select(item => item.Boundary.AbsoluteDay), Is.EqualTo(new long[] { 1, 2 }));
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));

        Assert.That(await viewModel.Live.StopAsync(), Is.True);
        Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Stopped));
        await viewModel.Live.DisposeAsync();
    }

    [Test]
    public async Task PopulationSelectionIsPassedExactlyAndPinnedAcrossTheRun()
    {
        var firstBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation, population: 0, populationRevision: "7");
        var first = new ObservationFileReader().Read(firstBytes);
        var second = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: first.RawDigest,
            day: 2,
            sequence: 2,
            population: 0,
            populationRevision: "8");
        var factory = new FakeHostFactory(firstBytes, second);
        var controller = new LiveSessionController(new ObservationFileReader(), factory);

        Assert.That(LiveObservationProfileContract.HostArguments(LiveObservationProfile.DailyMapAndStock),
            Is.EqualTo(new[] { "serve-daily-stdio-v1" }));
        Assert.That(LiveObservationProfileContract.HostArguments(LiveObservationProfile.DailyMapStockAndPopulation),
            Is.EqualTo(new[] { "serve-daily-stdio-v1", "--observation-profile", ObservationProfileNames.DailyMapStockAndPopulation }));
        Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
        Assert.That(factory.RequestedProfiles, Is.EqualTo(new[] { LiveObservationProfile.DailyMapStockAndPopulation }));
        Assert.That(controller.CurrentObservation!.Profile, Is.EqualTo(ObservationProfileNames.DailyMapStockAndPopulation));
        Assert.That(await controller.StepAsync(), Is.True);
        Assert.That(controller.CurrentObservation!.CityPopulation!.Rows.Single().Population, Is.Zero);
        Assert.That(controller.CurrentObservation.CityPopulation.Rows.Single().PopulationRevision, Is.EqualTo("8"));
        Assert.That(await controller.StopAsync(), Is.True);
        await controller.DisposeAsync();
    }

    [Test]
    public async Task PopulationSelectionRejectsLegacyInitialAndSuccessorWithoutFallback()
    {
        var legacyInitialFactory = new FakeHostFactory(CoreObservationFixture.Create(), []);
        var legacyInitialController = new LiveSessionController(new ObservationFileReader(), legacyInitialFactory);
        Assert.That(await legacyInitialController.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.False);
        Assert.That(legacyInitialFactory.RequestedProfiles,
            Is.EqualTo(new[] { LiveObservationProfile.DailyMapStockAndPopulation }));
        Assert.That(legacyInitialController.State, Is.EqualTo(LiveSessionState.Faulted));
        await legacyInitialController.DisposeAsync();

        var populationBytes = CoreObservationFixture.Create(profile: ObservationProfileNames.DailyMapStockAndPopulation);
        var populationStart = new ObservationFileReader().Read(populationBytes);
        var wrongSuccessor = CoreObservationFixture.Create(
            index: 1, previousDigest: populationStart.RawDigest, day: 2, sequence: 2);
        var successorFactory = new FakeHostFactory(populationBytes, wrongSuccessor);
        var successorController = new LiveSessionController(new ObservationFileReader(), successorFactory);
        Assert.That(await successorController.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
        Assert.That(await successorController.StepAsync(), Is.False);
        Assert.That(successorFactory.RequestedProfiles,
            Is.EqualTo(new[] { LiveObservationProfile.DailyMapStockAndPopulation }));
        Assert.That(successorController.State, Is.EqualTo(LiveSessionState.Faulted));
        Assert.That(successorController.CurrentObservation!.Profile,
            Is.EqualTo(ObservationProfileNames.DailyMapStockAndPopulation));
        await successorController.DisposeAsync();
    }

    [AvaloniaTest]
    public async Task SelectedCityInspectorDistinguishesOptInZeroFromLegacyUnobserved()
    {
        var firstBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation, population: 0, populationRevision: "9");
        var factory = new FakeHostFactory(firstBytes, firstBytes);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var window = new MainWindow(viewModel) { Width = 1280, Height = 800 };
        window.Show();
        window.UpdateLayout();
        var profileCombo = window.FindControl<ComboBox>("LiveObservationProfileCombo")!;
        Assert.That(profileCombo.IsEnabled, Is.True);
        Assert.That(viewModel.LiveObservationProfileChoice.Profile, Is.EqualTo(LiveObservationProfile.DailyMapAndStock));

        viewModel.LiveObservationProfileChoice = LiveObservationProfileContract.Options[1];
        Assert.That(await viewModel.Live.StartAsync(viewModel.LiveObservationProfileChoice.Profile), Is.True);
        window.UpdateLayout();
        Assert.That(profileCombo.IsEnabled, Is.False);
        viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
        var populationFact = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
        var revisionFact = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
        Assert.That(populationFact.DisplayValue, Is.EqualTo("0"));
        Assert.That(populationFact.AvailabilityLabel, Is.EqualTo("KNOWN"));
        Assert.That(revisionFact.DisplayValue, Is.EqualTo("9"));
        Assert.That(viewModel.CurrentObservation.Cities.Rows.Single().P8LocationId, Is.Null);
        Assert.That(factory.RequestedProfiles, Is.EqualTo(new[] { LiveObservationProfile.DailyMapStockAndPopulation }));

        await viewModel.Live.StopAsync();
        window.Close();
    }

    [AvaloniaTest]
    public Task LinkedNullP8CityReturnsToTheSamePausedLiveContextAndSelection() =>
        LinkedCityReturnCoreAsync(LiveObservationProfile.DailyMapStockAndPopulation);

    [AvaloniaTest]
    public Task LegacyLinkedCityRoundTripKeepsPopulationUnavailable() =>
        LinkedCityReturnCoreAsync(LiveObservationProfile.DailyMapAndStock);

    private async Task LinkedCityReturnCoreAsync(LiveObservationProfile profile)
    {
        var root = Path.Combine(Path.GetTempPath(), $"atlas-live-city-binding-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        MainWindowViewModel? viewModel = null;
        MainWindow? window = null;
        ControlledCityDocumentPicker? picker = null;
        try
        {
            var first = CoreObservationFixture.Create(
                profile: profile == LiveObservationProfile.DailyMapStockAndPopulation
                    ? ObservationProfileNames.DailyMapStockAndPopulation
                    : ObservationProfileNames.DailyMapAndStock,
                population: 0,
                populationRevision: "17");
            var factory = new FakeHostFactory(first, first);
            picker = new ControlledCityDocumentPicker();
            var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
            var bindingStore = new CitySessionBindingStore(Path.Combine(root, "bindings"));
            viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(
                fixtureDirectory, factory,
                (interval, token) => Task.Delay(Timeout.InfiniteTimeSpan, token), bindingStore);
            window = new MainWindow(viewModel, confirm: null, cityDocumentPathPicker: picker.PickAsync)
                { Width = 1280, Height = 800 };
            window.Show();
            window.UpdateLayout();

            Assert.That(await viewModel.Live.StartAsync(profile), Is.True);
            Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Paused));
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            window.UpdateLayout();
            Assert.That(viewModel.TryGetSelectedLiveCityContext(out var context), Is.True);
            Assert.That(context.Key.WorldId, Is.EqualTo(viewModel.Live.CurrentObservation!.WorldId));
            Assert.That(context.Key.RunId, Is.EqualTo(viewModel.Live.CurrentObservation.RunId));
            Assert.That(context.Key.CityId, Is.EqualTo("city-1"));
            Assert.That(context.P8LocationId, Is.Null);

            var populationBefore = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            var revisionBefore = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
            if (profile == LiveObservationProfile.DailyMapStockAndPopulation)
            {
                Assert.That(populationBefore.DisplayValue, Is.EqualTo("0"), "An observed zero remains distinct from an unavailable value.");
                Assert.That(populationBefore.AvailabilityLabel, Is.EqualTo("KNOWN"));
                Assert.That(revisionBefore.DisplayValue, Is.EqualTo("17"));
                Assert.That(revisionBefore.AvailabilityLabel, Is.EqualTo("KNOWN"));
            }
            else
            {
                Assert.That(populationBefore.DisplayValue, Is.EqualTo("Not observed in this profile"));
                Assert.That(revisionBefore.DisplayValue, Is.EqualTo("Not observed in this profile"));
            }

            var linkButton = window.FindControl<Button>("LinkSelectedCityButton")!;
            Assert.That(linkButton.IsVisible, Is.True);
            Assert.That(linkButton.IsEnabled, Is.True);
            var sourcePath = Path.Combine(root, "linked.city.json");
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "city", "seed-0.city.json"),
                sourcePath);

            var before = viewModel.Live.CurrentObservation!;
            var selected = viewModel.SelectedNavigationItem!.Key;
            linkButton.Focus();
            Assert.That(linkButton.IsFocused, Is.True);
            linkButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            await picker.Requested.Task.WaitAsync(TimeSpan.FromSeconds(2));
            var linkAction = window.CityBindingActionTaskForTests;
            Assert.That(picker.CallCount, Is.EqualTo(1));
            Assert.That(picker.LastTitle, Does.Contain("Link a validated City document"));
            Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(viewModel.Live.CurrentObservation!.RawDigest, Is.EqualTo(before.RawDigest));
            Assert.That(viewModel.TryGetSelectedLiveCityContext(out var pendingContext), Is.True);
            Assert.That(pendingContext.Key, Is.EqualTo(context.Key));
            Assert.That(viewModel.Live.CurrentObservation.Boundary, Is.EqualTo(before.Boundary));
            Assert.That(viewModel.Live.CurrentObservation.ObservationIndex, Is.EqualTo(before.ObservationIndex));

            var stepButton = window.FindControl<Button>("LiveStepButton")!;
            var resumeButton = window.FindControl<Button>("LiveResumeButton")!;
            Assert.That(stepButton.IsEnabled, Is.False);
            Assert.That(resumeButton.IsEnabled, Is.False);
            stepButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            resumeButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(factory.Session.AdvanceCalls, Is.Zero);
            Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(viewModel.Live.CurrentObservation!.RawDigest, Is.EqualTo(before.RawDigest));

            linkButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert.That(picker.CallCount, Is.EqualTo(1), "A second Link click is ignored while the first picker is pending.");
            Assert.That(factory.StartSessionCalls, Is.EqualTo(1), "The click path must keep the exact existing fake Host session.");
            picker.Select(sourcePath);
            await linkAction.WaitAsync(TimeSpan.FromSeconds(2));

            window.UpdateLayout();
            Assert.That(window.FindControl<Button>("LinkSelectedCityButton")!.IsVisible, Is.False);
            Assert.That(window.FindControl<Button>("OpenLinkedCityButton")!.IsVisible, Is.True);
            Assert.That(window.FindControl<Button>("RelinkSelectedCityButton")!.IsVisible, Is.True);
            var openLinkedButton = window.FindControl<Button>("OpenLinkedCityButton")!;
            Assert.That(openLinkedButton.IsEnabled, Is.True);
            var linked = bindingStore.Find(context.Key)!;
            Assert.That(linked.SourcePath, Is.EqualTo(Path.GetFullPath(sourcePath)));

            var cityPane = window.FindControl<Border>("CityPane")!;
            var cityPaneViewModel = (CityPaneViewModel)cityPane.DataContext!;
            Assert.That(cityPane.IsVisible, Is.True);
            Assert.That(cityPaneViewModel.DocumentTitle, Is.EqualTo("Linked live City document"));
            Assert.That(cityPaneViewModel.BindingSummary, Does.Contain("unplaced"));
            Assert.That(cityPaneViewModel.BindingSummary, Does.Contain(context.Key.WorldId));
            Assert.That(cityPaneViewModel.BindingSummary, Does.Contain(context.Key.RunId));
            Assert.That(cityPaneViewModel.BindingSummary, Does.Contain(context.Key.CityId));

            window.FindControl<Button>("ReturnToWorldFromCityButton")!.RaiseEvent(
                new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            window.UpdateLayout();
            Assert.That(cityPane.IsVisible, Is.False);
            Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(viewModel.Live.CurrentObservation!.RawDigest, Is.EqualTo(before!.RawDigest));
            Assert.That(viewModel.Live.CurrentObservation.WorldId, Is.EqualTo(before.WorldId));
            Assert.That(viewModel.Live.CurrentObservation.RunId, Is.EqualTo(before.RunId));
            Assert.That(viewModel.Live.CurrentObservation.Boundary.AbsoluteDay, Is.EqualTo(before.Boundary.AbsoluteDay));
            Assert.That(viewModel.Live.CurrentObservation.Boundary.CompletedSequence, Is.EqualTo(before.Boundary.CompletedSequence));
            Assert.That(viewModel.Live.CurrentObservation.ObservationIndex, Is.EqualTo(before.ObservationIndex));
            Assert.That(viewModel.SelectedNavigationItem!.Key, Is.EqualTo(selected));
            Assert.That(viewModel.TryGetSelectedLiveCityContext(out var returnedContext), Is.True);
            Assert.That(returnedContext.Key, Is.EqualTo(context.Key));
            Assert.That(returnedContext.P8LocationId, Is.Null);
            Assert.That(viewModel.Live.CanResume, Is.True);
            Assert.That(viewModel.Live.IsStale, Is.False);
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate"), Is.EqualTo(populationBefore));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision"), Is.EqualTo(revisionBefore));
            Assert.That(TopLevel.GetTopLevel(window)?.FocusManager?.GetFocusedElement(), Is.SameAs(openLinkedButton),
                "Returning from the linked City document restores keyboard focus to its Open linked action.");
            Assert.That(factory.Session.HasExited, Is.False);
            Assert.That(await viewModel.Live.StopAsync(), Is.True);
            Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Stopped));
            Assert.That(factory.Session.HasExited, Is.True);
        }
        finally
        {
            picker?.Cancel();
            if (viewModel?.Live.IsSessionActive == true)
            {
                await viewModel.Live.StopAsync();
            }

            if (window is not null)
            {
                window.Close();
                await window.ClosedCleanupTask;
            }
            else if (viewModel is not null)
            {
                await viewModel.Live.DisposeAsync();
            }

            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [AvaloniaTest]
    public async Task CancellingLiveCityLinkPickerLeavesTheBindingAndWorldViewUnchanged()
    {
        var root = Path.Combine(Path.GetTempPath(), $"atlas-live-city-cancel-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        MainWindowViewModel? viewModel = null;
        MainWindow? window = null;
        ControlledCityDocumentPicker? picker = null;
        try
        {
            var first = CoreObservationFixture.Create();
            var factory = new FakeHostFactory(first, first);
            picker = new ControlledCityDocumentPicker();
            var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
            var bindingStore = new CitySessionBindingStore(Path.Combine(root, "bindings"));
            viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(
                fixtureDirectory, factory,
                (interval, token) => Task.Delay(Timeout.InfiniteTimeSpan, token), bindingStore);
            window = new MainWindow(viewModel, confirm: null, cityDocumentPathPicker: picker.PickAsync)
                { Width = 1280, Height = 800 };
            window.Show();
            window.UpdateLayout();
            Assert.That(await viewModel.Live.StartAsync(), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            window.UpdateLayout();

            Assert.That(viewModel.TryGetSelectedLiveCityContext(out var context), Is.True);
            var bindingDirectory = Path.Combine(root, "bindings");
            Assert.That(Directory.Exists(bindingDirectory), Is.False);
            var before = viewModel.Live.CurrentObservation!;
            var selection = viewModel.SelectedNavigationItem!.Key;
            var linkButton = window.FindControl<Button>("LinkSelectedCityButton")!;
            linkButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            await picker.Requested.Task.WaitAsync(TimeSpan.FromSeconds(2));
            var linkAction = window.CityBindingActionTaskForTests;
            picker.Cancel();
            await linkAction.WaitAsync(TimeSpan.FromSeconds(2));

            window.UpdateLayout();
            Assert.That(bindingStore.Find(context.Key), Is.Null);
            Assert.That(Directory.Exists(bindingDirectory), Is.False, "Cancel must not create or change the binding manifest directory.");
            Assert.That(window.FindControl<Border>("CityPane")!.IsVisible, Is.False);
            Assert.That(linkButton.IsVisible, Is.True);
            Assert.That(window.FindControl<Button>("OpenLinkedCityButton")!.IsVisible, Is.False);
            Assert.That(picker.CallCount, Is.EqualTo(1));
            Assert.That(viewModel.Live.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(viewModel.Live.CurrentObservation!.RawDigest, Is.EqualTo(before.RawDigest));
            Assert.That(viewModel.SelectedNavigationItem!.Key, Is.EqualTo(selection));
            Assert.That(factory.StartSessionCalls, Is.EqualTo(1));
        }
        finally
        {
            picker?.Cancel();
            if (viewModel?.Live.IsSessionActive == true)
            {
                await viewModel.Live.StopAsync();
            }

            if (window is not null)
            {
                window.Close();
                await window.ClosedCleanupTask;
            }
            else if (viewModel is not null)
            {
                await viewModel.Live.DisposeAsync();
            }

            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [AvaloniaTest]
    public async Task SelectingNonLocalCityFileShowsUnavailableNoticeWithoutWritingBinding()
    {
        var root = Path.Combine(Path.GetTempPath(), $"atlas-live-city-nonlocal-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        MainWindowViewModel? viewModel = null;
        MainWindow? window = null;
        ControlledCityDocumentPicker? picker = null;
        var noticeTitles = new List<string>();
        var noticeMessages = new List<string>();
        try
        {
            var first = CoreObservationFixture.Create();
            var factory = new FakeHostFactory(first, first);
            picker = new ControlledCityDocumentPicker();
            var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
            var bindingStore = new CitySessionBindingStore(Path.Combine(root, "bindings"));
            viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(
                fixtureDirectory, factory,
                (interval, token) => Task.Delay(Timeout.InfiniteTimeSpan, token), bindingStore);
            window = new MainWindow(viewModel, confirm: null, cityDocumentPathPicker: picker.PickAsync,
                showNotice: (title, message) =>
                {
                    noticeTitles.Add(title);
                    noticeMessages.Add(message);
                    return Task.CompletedTask;
                })
                { Width = 1280, Height = 800 };
            window.Show();
            window.UpdateLayout();
            Assert.That(await viewModel.Live.StartAsync(), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            window.UpdateLayout();

            Assert.That(viewModel.TryGetSelectedLiveCityContext(out var context), Is.True);
            var linkButton = window.FindControl<Button>("LinkSelectedCityButton")!;
            linkButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            await picker.Requested.Task.WaitAsync(TimeSpan.FromSeconds(2));
            var linkAction = window.CityBindingActionTaskForTests;
            picker.Select(null);
            await linkAction.WaitAsync(TimeSpan.FromSeconds(2));

            window.UpdateLayout();
            Assert.That(noticeTitles, Does.Contain("City document unavailable"));
            Assert.That(noticeMessages.Single(), Does.Contain("local file"));
            Assert.That(bindingStore.Find(context.Key), Is.Null);
            Assert.That(Directory.Exists(Path.Combine(root, "bindings")), Is.False);
            Assert.That(window.FindControl<Border>("CityPane")!.IsVisible, Is.False);
            Assert.That(linkButton.IsVisible, Is.True);
        }
        finally
        {
            picker?.Cancel();
            if (viewModel?.Live.IsSessionActive == true)
            {
                await viewModel.Live.StopAsync();
            }

            if (window is not null)
            {
                window.Close();
                await window.ClosedCleanupTask;
            }
            else if (viewModel is not null)
            {
                await viewModel.Live.DisposeAsync();
            }

            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [AvaloniaTest]
    public async Task ChangedLinkedCityDocumentShowsStaleStatusAndKeepsRelinkAction()
    {
        var root = Path.Combine(Path.GetTempPath(), $"atlas-live-city-stale-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        MainWindowViewModel? viewModel = null;
        MainWindow? window = null;
        ControlledCityDocumentPicker? picker = null;
        var notices = new List<string>();
        try
        {
            var first = CoreObservationFixture.Create();
            var factory = new FakeHostFactory(first, first);
            picker = new ControlledCityDocumentPicker();
            var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
            var bindingDirectory = Path.Combine(root, "bindings");
            var bindingStore = new CitySessionBindingStore(bindingDirectory);
            viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(
                fixtureDirectory, factory,
                (interval, token) => Task.Delay(Timeout.InfiniteTimeSpan, token), bindingStore);
            window = new MainWindow(viewModel, confirm: null, cityDocumentPathPicker: picker.PickAsync,
                showNotice: (title, _) => { notices.Add(title); return Task.CompletedTask; })
                { Width = 1280, Height = 800 };
            window.Show();
            window.UpdateLayout();
            Assert.That(await viewModel.Live.StartAsync(), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            window.UpdateLayout();
            Assert.That(viewModel.TryGetSelectedLiveCityContext(out var context), Is.True);

            var sourcePath = Path.Combine(root, "linked.city.json");
            File.Copy(Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "city", "seed-0.city.json"), sourcePath);
            var service = new CitySessionBindingService(new CityDocumentReader(), bindingStore);
            await service.LinkFileAsync(context.Key, sourcePath, CityBindingWriteMode.Link,
                () => viewModel.TryGetSelectedLiveCityContext(out var current) ? current : null);
            viewModel.RefreshCityBindingActions();
            var manifestPath = Directory.GetFiles(bindingDirectory, "*.json").Single();
            var manifestBeforeOpen = File.ReadAllBytes(manifestPath);

            File.Copy(
                Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "city", "seed-minus-1.city.json"),
                sourcePath,
                overwrite: true);
            window.FindControl<Button>("OpenLinkedCityButton")!.RaiseEvent(
                new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            var openAction = window.CityBindingActionTaskForTests;
            await openAction.WaitAsync(TimeSpan.FromSeconds(2));
            window.UpdateLayout();

            Assert.That(notices, Does.Contain("City document association unavailable"));
            Assert.That(bindingStore.Find(context.Key), Is.Not.Null, "A stale document report must retain the existing binding for explicit Relink.");
            Assert.That(File.ReadAllBytes(manifestPath), Is.EqualTo(manifestBeforeOpen));
            Assert.That(viewModel.CityBindingStatus, Does.Contain("stale or unavailable"));
            Assert.That(viewModel.CityBindingStatus, Does.Contain("use Relink"));
            Assert.That(window.FindControl<Button>("OpenLinkedCityButton")!.IsVisible, Is.False);
            Assert.That(window.FindControl<Button>("RelinkSelectedCityButton")!.IsVisible, Is.True);
            Assert.That(window.FindControl<Border>("CityPane")!.IsVisible, Is.False);
        }
        finally
        {
            picker?.Cancel();
            if (viewModel?.Live.IsSessionActive == true)
            {
                await viewModel.Live.StopAsync();
            }

            if (window is not null)
            {
                window.Close();
                await window.ClosedCleanupTask;
            }
            else if (viewModel is not null)
            {
                await viewModel.Live.DisposeAsync();
            }

            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private sealed class ControlledCityDocumentPicker
    {
        private readonly TaskCompletionSource<CityDocumentPickerResult> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int CallCount { get; private set; }
        public string? LastTitle { get; private set; }
        public TaskCompletionSource Requested { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<CityDocumentPickerResult> PickAsync(string title)
        {
            CallCount++;
            LastTitle = title;
            Requested.TrySetResult();
            return _result.Task;
        }

        public void Cancel() => _result.TrySetResult(CityDocumentPickerResult.Cancelled);
        public void Select(string? localPath) => _result.TrySetResult(CityDocumentPickerResult.Selected(localPath));
    }

    [Test]
    public async Task PauseWaitsForAdmittedAdvanceAndDoesNotAdmitAnotherDay()
    {
        var (first, second) = CorePair();
        var factory = new FakeHostFactory(first, second)
        {
            HoldNextAdvance = true
        };
        var reader = new ObservationFileReader();
        var controller = new LiveSessionController(reader, factory,
            (interval, token) => Task.Delay(Timeout.InfiniteTimeSpan, token));

        Assert.That(await controller.StartAsync(), Is.True);
        Assert.That(controller.Resume(), Is.True);
        await factory.Session.AdvanceStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

        var pause = controller.PauseAsync();
        Assert.That(controller.State, Is.EqualTo(LiveSessionState.Pausing));
        Assert.That(pause.IsCompleted, Is.False);
        factory.Session.ReleaseAdvance();
        Assert.That(await pause.WaitAsync(TimeSpan.FromSeconds(2)), Is.True);

        Assert.That(controller.State, Is.EqualTo(LiveSessionState.Paused));
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        Assert.That(await controller.StopAsync(), Is.True);
        await controller.DisposeAsync();
    }

    [Test]
    public async Task PaceChangeReschedulesFutureDelayWithoutAnExtraAdvance()
    {
        var (first, second) = CorePair();
        var factory = new FakeHostFactory(first, second);
        var intervals = new ConcurrentQueue<TimeSpan>();
        var delayObserved = new SemaphoreSlim(0);
        var controller = new LiveSessionController(new ObservationFileReader(), factory, async (interval, token) =>
        {
            intervals.Enqueue(interval);
            delayObserved.Release();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
        });

        Assert.That(await controller.StartAsync(), Is.True);
        Assert.That(controller.Resume(), Is.True);
        await delayObserved.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.That(intervals.TryPeek(out var initialInterval), Is.True);
        Assert.That(initialInterval, Is.EqualTo(TimeSpan.FromMilliseconds(1000)));

        controller.SelectedPace = controller.PaceOptions.Single(option => option.Pace == LivePace.Fast);
        await delayObserved.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.That(intervals.Last(), Is.EqualTo(TimeSpan.FromMilliseconds(250)));
        Assert.That(await controller.PauseAsync(), Is.True);
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        Assert.That(await controller.StopAsync(), Is.True);
        await controller.DisposeAsync();
        delayObserved.Dispose();
    }

    [Test]
    public async Task InvalidSuccessorFaultsAndKeepsLastValidCutStaleWithoutRetry()
    {
        var (first, _) = CorePair();
        var invalidSuccessor = CoreObservationFixture.Create(index: 3, previousDigest: "wrong", day: 3, sequence: 3);
        var factory = new FakeHostFactory(first, invalidSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        Assert.That(await controller.StartAsync(), Is.True);
        var lastValidDigest = viewModel.CurrentObservation.RawDigest;
        Assert.That(await controller.StepAsync(), Is.False);
        Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
        Assert.That(controller.IsStale, Is.True);
        Assert.That(controller.BoundaryLabel, Is.EqualTo("Day 1 · sequence 1"));
        Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(lastValidDigest));
        Assert.That(viewModel.CurrentObservation.Boundary, Is.EqualTo(new ObservationBoundary(1, 1)));
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        Assert.That(await controller.StepAsync(), Is.False);
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(lastValidDigest));
        await controller.DisposeAsync();
    }

    [Test]
    public async Task RejectedPopulationSuccessorMarksLastValidInspectorValueStale()
    {
        var first = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var firstDocument = new ObservationFileReader().Read(first);
        var invalidSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: "incorrect-predecessor",
            day: 2,
            sequence: 2,
            population: 41,
            populationRevision: "5");
        var factory = new FakeHostFactory(first, invalidSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
        viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
        Assert.That(await controller.StepAsync(), Is.False);
        Assert.That(controller.IsStale, Is.True);
        Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(firstDocument.RawDigest));

        var population = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
        var revision = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
        Assert.That(population.DisplayValue, Is.EqualTo("40"));
        Assert.That(population.AvailabilityLabel, Is.EqualTo("STALE · LAST VALID CUT"));
        Assert.That(revision.DisplayValue, Is.EqualTo("4"));
        Assert.That(revision.AvailabilityLabel, Is.EqualTo("STALE · LAST VALID CUT"));
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        await controller.DisposeAsync();
    }

    [Test]
    public async Task ImportedPopulationSuccessorConflictIsRejectedBeforeLiveAdmission()
    {
        var firstBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var reader = new ObservationFileReader();
        var first = reader.Read(firstBytes);
        var importedSuccessorBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: first.RawDigest,
            day: 2,
            sequence: 2,
            population: 42,
            populationRevision: "6");
        var contradictoryLiveSuccessorBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: first.RawDigest,
            day: 2,
            sequence: 2,
            population: 43,
            populationRevision: "7");
        var importedPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-imported-successor-{Guid.NewGuid():N}.atlas-observation.json");
        var factory = new FakeHostFactory(firstBytes, contradictoryLiveSuccessorBytes);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;
        var captured = new List<ObservationDocument>();
        controller.ObservationCaptured += (current, _) => captured.Add(current);

        try
        {
            await File.WriteAllBytesAsync(importedPath, importedSuccessorBytes);
            Assert.That(await viewModel.LoadObservationFileAsync(importedPath), Is.True);
            Assert.That(viewModel.CurrentObservation.RawDigest,
                Is.EqualTo(reader.Read(importedSuccessorBytes).RawDigest));

            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            var selected = viewModel.SelectedNavigationItem!.Key;
            var acceptedFirstDigest = first.RawDigest;
            Assert.That(captured.Select(observation => observation.RawDigest), Is.EqualTo(new[] { acceptedFirstDigest }));

            Assert.That(await controller.StepAsync(), Is.False,
                "A contradictory population successor must be rejected before the controller admits or publishes it.");
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
            Assert.That(controller.IsStale, Is.True);
            Assert.That(controller.CurrentObservation!.RawDigest, Is.EqualTo(acceptedFirstDigest));
            Assert.That(controller.BoundaryLabel, Is.EqualTo("Day 1 · sequence 1"));
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(acceptedFirstDigest));
            Assert.That(viewModel.SelectedNavigationItem!.Key, Is.EqualTo(selected));
            Assert.That(captured.Select(observation => observation.RawDigest), Is.EqualTo(new[] { acceptedFirstDigest }),
                "The rejected live body is not announced as an accepted observation.");

            var population = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            var revision = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
            Assert.That(population.DisplayValue, Is.EqualTo("40"));
            Assert.That(population.AvailabilityLabel, Is.EqualTo("STALE · LAST VALID CUT"));
            Assert.That(revision.DisplayValue, Is.EqualTo("4"));
            Assert.That(revision.AvailabilityLabel, Is.EqualTo("STALE · LAST VALID CUT"));
            Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
            Assert.That(factory.Session.HasExited, Is.True);
        }
        finally
        {
            await controller.DisposeAsync();
            File.Delete(importedPath);
        }
    }

    [Test]
    public async Task ImportedPopulationDayOneConflictRejectsLiveStartWithoutAcceptingACut()
    {
        var importedBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var contradictoryStartBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 41,
            populationRevision: "4");
        var reader = new ObservationFileReader();
        var imported = reader.Read(importedBytes);
        var importedPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-imported-day-one-{Guid.NewGuid():N}.atlas-observation.json");
        var factory = new FakeHostFactory(contradictoryStartBytes, []);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;
        var capturedCount = 0;
        controller.ObservationCaptured += (_, _) => capturedCount++;

        try
        {
            await File.WriteAllBytesAsync(importedPath, importedBytes);
            Assert.That(await viewModel.LoadObservationFileAsync(importedPath), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            var selected = viewModel.SelectedNavigationItem!.Key;
            var importedPopulation = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            var importedRevision = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
            Assert.That(importedPopulation.DisplayValue, Is.EqualTo("40"));
            Assert.That(importedPopulation.AvailabilityLabel, Is.EqualTo("KNOWN"));

            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.False);
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
            Assert.That(controller.CurrentObservation, Is.Null);
            Assert.That(controller.HasLiveView, Is.False);
            Assert.That(controller.IsStale, Is.False);
            Assert.That(controller.BoundaryLabel, Is.EqualTo("No live observation yet"));
            Assert.That(capturedCount, Is.Zero, "The contradictory Day 1 body is never announced as accepted.");
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(imported.RawDigest));
            Assert.That(viewModel.SelectedNavigationItem!.Key, Is.EqualTo(selected));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate"),
                Is.EqualTo(importedPopulation));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision"),
                Is.EqualTo(importedRevision));
            Assert.That(factory.Session.HasExited, Is.True);
            Assert.That(factory.StartSessionCalls, Is.EqualTo(1));
        }
        finally
        {
            await controller.DisposeAsync();
            File.Delete(importedPath);
        }
    }

    [Test]
    public async Task PopulationEvidenceLedgerSwitchesWhenAnEndedLiveLifecycleImportsAnotherContext()
    {
        var firstBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var first = new ObservationFileReader().Read(firstBytes);
        var invalidSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: "wrong-predecessor",
            day: 2,
            sequence: 2,
            population: 42,
            populationRevision: "6");
        var otherContextBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            worldId: "world:33333333333333333333333333333333",
            runId: "run:44444444444444444444444444444444",
            population: 30,
            populationRevision: "2");
        var conflictingOldContextBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 41,
            populationRevision: "4");
        var otherContextPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-context-switch-{Guid.NewGuid():N}.atlas-observation.json");
        var oldContextPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-context-return-{Guid.NewGuid():N}.atlas-observation.json");
        var factory = new FakeHostFactory(firstBytes, invalidSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        try
        {
            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
            Assert.That(await controller.StepAsync(), Is.False);
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
            Assert.That(controller.CurrentObservation!.RawDigest, Is.EqualTo(first.RawDigest));

            await File.WriteAllBytesAsync(otherContextPath, otherContextBytes);
            Assert.That(await viewModel.LoadObservationFileAsync(otherContextPath), Is.True);
            var otherContext = new ObservationFileReader().Read(otherContextBytes);
            Assert.That(viewModel.CurrentObservation.RunId, Is.EqualTo(otherContext.RunId));

            await File.WriteAllBytesAsync(oldContextPath, conflictingOldContextBytes);
            Assert.That(await viewModel.LoadObservationFileAsync(oldContextPath), Is.True,
                "An admitted import after the live lifecycle ends switches the bounded ledger context.");
            var oldContextConflict = new ObservationFileReader().Read(conflictingOldContextBytes);
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(oldContextConflict.RawDigest));
            Assert.That(viewModel.CurrentObservation.RunId, Is.EqualTo(first.RunId));
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate").DisplayValue,
                Is.EqualTo("41"));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate").AvailabilityLabel,
                Is.EqualTo("KNOWN"));
            Assert.That(factory.StartSessionCalls, Is.EqualTo(1), "A file context switch never starts another Host session.");
        }
        finally
        {
            await controller.DisposeAsync();
            File.Delete(otherContextPath);
            File.Delete(oldContextPath);
        }
    }

    [Test]
    public async Task ImportCompletingAfterLiveStartCannotReplacePresentationOrBreakNextAdvance()
    {
        var firstBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var reader = new ObservationFileReader();
        var first = reader.Read(firstBytes);
        var secondBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: first.RawDigest,
            day: 2,
            sequence: 2,
            population: 42,
            populationRevision: "5");
        var otherContextBytes = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            worldId: "world:55555555555555555555555555555555",
            runId: "run:66666666666666666666666666666666",
            population: 20,
            populationRevision: "3");
        var importPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-import-pending-live-start-{Guid.NewGuid():N}.atlas-observation.json");
        var readStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var factory = new FakeHostFactory(firstBytes, secondBytes);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(
            fixtureDirectory,
            factory,
            readObservationFileAsync: async (path, cancellationToken) =>
            {
                readStarted.TrySetResult();
                await releaseRead.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
                return await reader.ReadFileAsync(path, cancellationToken).ConfigureAwait(false);
            });
        var controller = viewModel.Live;
        Task<bool>? importTask = null;

        try
        {
            await File.WriteAllBytesAsync(importPath, otherContextBytes);
            importTask = viewModel.LoadObservationFileAsync(importPath);
            await readStarted.Task.WaitAsync(TimeSpan.FromSeconds(2));

            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Idle));
            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(controller.CurrentObservation!.RawDigest, Is.EqualTo(first.RawDigest));
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            var selected = viewModel.SelectedNavigationItem!.Key;
            var liveChoiceDigests = viewModel.ObservationChoices.Select(choice => choice.Observation.RawDigest).ToArray();

            releaseRead.TrySetResult();
            Assert.That(await importTask.WaitAsync(TimeSpan.FromSeconds(2)), Is.False,
                "An import that finishes after Start is rejected before it can clear the live presentation.");
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(controller.CurrentObservation!.RawDigest, Is.EqualTo(first.RawDigest));
            Assert.That(controller.BoundaryLabel, Is.EqualTo("Day 1 · sequence 1"));
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(first.RawDigest));
            Assert.That(viewModel.SelectedNavigationItem!.Key, Is.EqualTo(selected));
            Assert.That(viewModel.ObservationChoices.Select(choice => choice.Observation.RawDigest),
                Is.EqualTo(liveChoiceDigests));
            Assert.That(viewModel.StatusMessage, Does.Contain("live session became active"));

            Assert.That(await controller.StepAsync(), Is.True,
                "The retained Day 1 presentation remains available to the normal live successor path.");
            var second = reader.Read(secondBytes);
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Paused));
            Assert.That(controller.CurrentObservation!.RawDigest, Is.EqualTo(second.RawDigest));
            Assert.That(controller.BoundaryLabel, Is.EqualTo("Day 2 · sequence 2"));
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(second.RawDigest));
            Assert.That(viewModel.SelectedNavigationItem!.Key, Is.EqualTo(selected));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate").DisplayValue,
                Is.EqualTo("42"));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate").AvailabilityLabel,
                Is.EqualTo("KNOWN"));
            Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
            Assert.That(factory.Session.HasExited, Is.False);
        }
        finally
        {
            releaseRead.TrySetResult();
            if (importTask is not null && !importTask.IsCompleted)
            {
                await importTask;
            }

            if (controller.IsSessionActive)
            {
                await controller.StopAsync();
            }

            await controller.DisposeAsync();
            File.Delete(importPath);
        }
    }

    [Test]
    public async Task RejectsConflictingPopulationCutAfterLivePresentationReset()
    {
        var first = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var reader = new ObservationFileReader();
        var firstDocument = reader.Read(first);
        var invalidSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 2,
            previousDigest: "wrong-predecessor",
            day: 3,
            sequence: 3,
            population: 50,
            populationRevision: "8");
        var validRecordedSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: firstDocument.RawDigest,
            day: 2,
            sequence: 2,
            population: 42,
            populationRevision: "6");
        var conflictingFirst = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 41,
            populationRevision: "4");
        var workDirectory = TestContext.CurrentContext.WorkDirectory;
        var successorPath = Path.Combine(workDirectory, $"population-reset-successor-{Guid.NewGuid():N}.atlas-observation.json");
        var conflictPath = Path.Combine(workDirectory, $"population-reset-conflict-{Guid.NewGuid():N}.atlas-observation.json");
        await File.WriteAllBytesAsync(successorPath, validRecordedSuccessor);
        await File.WriteAllBytesAsync(conflictPath, conflictingFirst);

        var factory = new FakeHostFactory(first, invalidSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;
        try
        {
            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            Assert.That(await controller.StepAsync(), Is.False);
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));

            Assert.That(await viewModel.LoadObservationFileAsync(successorPath), Is.True,
                "Opening a valid recorded successor clears the live presentation choices.");
            var activeDocument = reader.Read(validRecordedSuccessor);
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(activeDocument.RawDigest));
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            var activePopulation = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            var activeRevision = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
            var activeChoiceCount = viewModel.ObservationChoices.Count;

            Assert.That(await viewModel.LoadObservationFileAsync(conflictPath), Is.False,
                "The previously admitted population cut remains protected after the live presentation reset.");
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(activeDocument.RawDigest));
            Assert.That(viewModel.SelectedEntityIdentity, Does.EndWith("· city · city-1"));
            Assert.That(viewModel.ObservationChoices, Has.Count.EqualTo(activeChoiceCount));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate"), Is.EqualTo(activePopulation));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision"), Is.EqualTo(activeRevision));
            Assert.That(activePopulation.DisplayValue, Is.EqualTo("42"));
            Assert.That(activeRevision.DisplayValue, Is.EqualTo("6"));
            Assert.That(viewModel.StatusMessage, Does.Contain("conflicting population"));
        }
        finally
        {
            await controller.DisposeAsync();
            File.Delete(successorPath);
            File.Delete(conflictPath);
        }
    }

    [Test]
    public async Task RejectsConflictingPopulationCutAfterLiveHistoryEviction()
    {
        var first = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var reader = new ObservationFileReader();
        var firstDocument = reader.Read(first);
        var second = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: firstDocument.RawDigest,
            day: 2,
            sequence: 2,
            population: 42,
            populationRevision: "6");
        var secondDocument = reader.Read(second);
        var third = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 2,
            previousDigest: secondDocument.RawDigest,
            day: 3,
            sequence: 3,
            population: 44,
            populationRevision: "8");
        var conflict = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 41,
            populationRevision: "4");
        var conflictPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-evicted-conflict-{Guid.NewGuid():N}.atlas-observation.json");
        await File.WriteAllBytesAsync(conflictPath, conflict);

        var factory = new FakeHostFactory(first, second);
        factory.EnqueueAdvance(third);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;
        try
        {
            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            Assert.That(await controller.StepAsync(), Is.True);
            Assert.That(await controller.StepAsync(), Is.True);
            Assert.That(viewModel.ObservationChoices.Any(choice =>
                StringComparer.Ordinal.Equals(choice.Observation.RawDigest, firstDocument.RawDigest)), Is.False,
                "The first live cut has been evicted from the bounded two-choice presentation list.");

            var activeDocument = reader.Read(third);
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(activeDocument.RawDigest));
            var activePopulation = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            var activeRevision = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
            var activeChoiceCount = viewModel.ObservationChoices.Count;

            Assert.That(await viewModel.LoadObservationFileAsync(conflictPath), Is.False,
                "A cut evicted from display history still has admitted population evidence for this run.");
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(activeDocument.RawDigest));
            Assert.That(viewModel.SelectedEntityIdentity, Does.EndWith("· city · city-1"));
            Assert.That(viewModel.ObservationChoices, Has.Count.EqualTo(activeChoiceCount));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate"), Is.EqualTo(activePopulation));
            Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision"), Is.EqualTo(activeRevision));
            Assert.That(activePopulation.DisplayValue, Is.EqualTo("44"));
            Assert.That(activeRevision.DisplayValue, Is.EqualTo("8"));
            Assert.That(viewModel.StatusMessage, Does.Contain("conflicting population"));
        }
        finally
        {
            await controller.DisposeAsync();
            File.Delete(conflictPath);
        }
    }

    [Test]
    public async Task WellFormedWrongPredecessorDigestRejectsPopulationSuccessor()
    {
        var first = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var firstDocument = new ObservationFileReader().Read(first);
        var wrongDigest = new string('0', 64);
        Assert.That(wrongDigest, Is.Not.EqualTo(firstDocument.RawDigest));
        var wrongSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: wrongDigest,
            day: 2,
            sequence: 2,
            population: 41,
            populationRevision: "5");
        var factory = new FakeHostFactory(first, wrongSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
        viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
        var initialDigest = viewModel.CurrentObservation.RawDigest;
        Assert.That(await controller.StepAsync(), Is.False);
        Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
        Assert.That(controller.IsStale, Is.True);
        Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(initialDigest));
        Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate").AvailabilityLabel,
            Is.EqualTo("STALE · LAST VALID CUT"));
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        await controller.DisposeAsync();
    }

    [Test]
    public async Task InvalidPopulationRowSuccessorIsRejectedWithoutReplacingLastValidCut()
    {
        var first = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var firstDocument = new ObservationFileReader().Read(first);
        var invalidSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: firstDocument.RawDigest,
            day: 2,
            sequence: 2,
            populationRows: [new CityPopulationRow("city-1", -1, "5")]);
        var factory = new FakeHostFactory(first, invalidSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
        viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
        Assert.That(await controller.StepAsync(), Is.False);
        Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
        Assert.That(controller.IsStale, Is.True);
        Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(firstDocument.RawDigest));
        Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate").DisplayValue, Is.EqualTo("40"));
        Assert.That(viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision").DisplayValue, Is.EqualTo("4"));
        Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
        await controller.DisposeAsync();
    }

    [Test]
    public async Task LaterValidPopulationObservationReplacesStaleDisplayWithoutResumingFaultedSession()
    {
        var first = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            population: 40,
            populationRevision: "4");
        var firstDocument = new ObservationFileReader().Read(first);
        var invalidSuccessor = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: "incorrect-predecessor",
            day: 2,
            sequence: 2,
            population: 41,
            populationRevision: "5");
        var recovered = CoreObservationFixture.Create(
            profile: ObservationProfileNames.DailyMapStockAndPopulation,
            index: 1,
            previousDigest: firstDocument.RawDigest,
            day: 2,
            sequence: 2,
            population: 42,
            populationRevision: "6");
        var recoveredPath = Path.Combine(TestContext.CurrentContext.WorkDirectory,
            $"population-freshness-recovery-{Guid.NewGuid():N}.atlas-observation.json");

        var factory = new FakeHostFactory(first, invalidSuccessor);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        try
        {
            await File.WriteAllBytesAsync(recoveredPath, recovered);
            Assert.That(await controller.StartAsync(LiveObservationProfile.DailyMapStockAndPopulation), Is.True);
            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            Assert.That(await controller.StepAsync(), Is.False);
            Assert.That(controller.IsStale, Is.True);

            var stalePopulation = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            Assert.That(stalePopulation.DisplayValue, Is.EqualTo("40"));
            Assert.That(stalePopulation.AvailabilityLabel, Is.EqualTo("STALE · LAST VALID CUT"));

            Assert.That(await viewModel.LoadObservationFileAsync(recoveredPath), Is.True);
            var recoveredDocument = new ObservationFileReader().Read(recovered);
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(recoveredDocument.RawDigest));
            Assert.That(viewModel.CurrentObservation.Profile, Is.EqualTo(ObservationProfileNames.DailyMapStockAndPopulation));
            Assert.That(viewModel.CurrentObservation.WorldId, Is.EqualTo(firstDocument.WorldId));
            Assert.That(viewModel.CurrentObservation.RunId, Is.EqualTo(firstDocument.RunId));
            Assert.That(viewModel.CurrentObservation.Boundary, Is.EqualTo(new ObservationBoundary(2, 2)));

            viewModel.SelectEntity(new AtlasEntityKey(AtlasEntityKind.City, "city-1"));
            var knownPopulation = viewModel.InspectorFacts.Single(fact => fact.Name == "Population aggregate");
            var knownRevision = viewModel.InspectorFacts.Single(fact => fact.Name == "Population revision");
            Assert.That(knownPopulation.DisplayValue, Is.EqualTo("42"));
            Assert.That(knownPopulation.AvailabilityLabel, Is.EqualTo("KNOWN"));
            Assert.That(knownRevision.DisplayValue, Is.EqualTo("6"));
            Assert.That(knownRevision.AvailabilityLabel, Is.EqualTo("KNOWN"));

            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
            Assert.That(controller.IsStale, Is.True,
                "A later valid displayed observation does not resume or rewrite the failed live session.");
            Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
            Assert.That(factory.StartSessionCalls, Is.EqualTo(1));
        }
        finally
        {
            await controller.DisposeAsync();
            File.Delete(recoveredPath);
        }
    }

    [AvaloniaTest]
    public async Task FaultDisposalKeepsDispatcherResponsiveAndReapsOwnedChild()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Ignore("The controlled child-process shutdown case requires Windows.");
        }

        var (first, _) = CorePair();
        var invalidSuccessor = CoreObservationFixture.Create(index: 3, previousDigest: "wrong", day: 3, sequence: 3);
        var childSession = StartLongRunningChildSession();
        var processId = childSession.ProcessId;
        using var childMonitor = Process.GetProcessById(processId);
        var factory = new FakeHostFactory(first, invalidSuccessor, childSession);
        var fixtureDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var viewModel = MainWindowViewModel.LoadBundledDemoForLiveTests(fixtureDirectory, factory);
        var controller = viewModel.Live;

        try
        {
            Assert.That(await controller.StartAsync(), Is.True);
            var lastValidDigest = viewModel.CurrentObservation.RawDigest;
            var dispatcherProbe = new TaskCompletionSource<(bool HasDispatcherAccess, bool ChildStillRunning)>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            _ = Task.Run(async () =>
            {
                await Task.Delay(150);
                Dispatcher.UIThread.Post(() => dispatcherProbe.TrySetResult(
                    (Dispatcher.UIThread.CheckAccess(), !childMonitor.HasExited)));
            });

            var step = controller.StepAsync();
            var probeResult = await dispatcherProbe.Task.WaitAsync(TimeSpan.FromSeconds(2));

            Assert.That(probeResult.HasDispatcherAccess, Is.True);
            Assert.That(probeResult.ChildStillRunning, Is.True,
                "The dispatcher callback must run during the graceful-shutdown window, before forced termination.");
            Assert.That(step.IsCompleted, Is.False,
                "The controller must remain in its async disposal path while the child is still within the grace period.");
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(lastValidDigest));
            var concurrentStep = controller.StepAsync();
            Assert.That(concurrentStep.IsCompleted, Is.True,
                "A concurrent step must be rejected while the original cut is being validated and disposed.");
            Assert.That(await concurrentStep, Is.False);

            Assert.That(await step.WaitAsync(TimeSpan.FromSeconds(8)), Is.False);
            Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
            Assert.That(controller.IsStale, Is.True);
            Assert.That(controller.BoundaryLabel, Is.EqualTo("Day 1 · sequence 1"));
            Assert.That(viewModel.CurrentObservation.RawDigest, Is.EqualTo(lastValidDigest));
            Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1));
            Assert.That(await controller.StepAsync(), Is.False);
            Assert.That(factory.Session.AdvanceCalls, Is.EqualTo(1), "Faulted disposal must not admit another advance.");
            Assert.That(childMonitor.HasExited, Is.True);
            Assert.That(IsProcessAlive(processId), Is.False);
        }
        finally
        {
            await controller.DisposeAsync();
            await childSession.DisposeAsync();
        }
    }

    [Test]
    public async Task StartupFailureExplainsThatNoLiveCutWasCaptured()
    {
        var factory = new FakeHostFactory([], []) { FailStart = true };
        var controller = new LiveSessionController(new ObservationFileReader(), factory);

        Assert.That(await controller.StartAsync(), Is.False);

        Assert.That(controller.State, Is.EqualTo(LiveSessionState.Faulted));
        Assert.That(controller.IsStale, Is.False);
        Assert.That(controller.BoundaryLabel, Is.EqualTo("No live observation yet"));
        Assert.That(controller.StateLabel, Does.Contain("no live observation was captured"));
        Assert.That(controller.StateLabel, Does.Not.Contain("stale"));
        Assert.That(controller.HasFailure, Is.True);
        Assert.That(controller.FailureDetail, Does.Contain("controlled startup failure"));
        Assert.That(controller.StatusMessage, Does.Contain("controlled startup failure"));

        await controller.DisposeAsync();
    }

    private sealed class FakeHostFactory(byte[] first, byte[] second, IAsyncDisposable? disposalTarget = null) : ILiveHostSessionFactory
    {
        public FakeSession Session { get; } = new(first, second, disposalTarget);
        public bool HoldNextAdvance { get => Session.HoldAdvance; init => Session.HoldAdvance = value; }
        public bool FailStart { get => Session.FailStart; init => Session.FailStart = value; }
        public int StartSessionCalls { get; private set; }

        public List<LiveObservationProfile> RequestedProfiles { get; } = [];

        public void EnqueueAdvance(byte[] response) => Session.EnqueueAdvance(response);

        public ILiveHostSession StartSession(LiveObservationProfile profile)
        {
            StartSessionCalls++;
            RequestedProfiles.Add(profile);
            return Session;
        }
    }

    private static (byte[] First, byte[] Second) CorePair()
    {
        var first = CoreObservationFixture.Create();
        var firstDocument = new ObservationFileReader().Read(first);
        var second = CoreObservationFixture.Create(index: 1, previousDigest: firstDocument.RawDigest,
            day: 2, sequence: 2, quantity: 25, marketRevision: "2");
        return (first, second);
    }

    private sealed class FakeSession(byte[] first, byte[] second, IAsyncDisposable? disposalTarget = null) : ILiveHostSession
    {
        private readonly TaskCompletionSource<LiveHostReply> _heldAdvance = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly List<byte[]> _advanceResponses = [second];
        private int _requestId;

        public bool HoldAdvance { get; set; }
        public bool FailStart { get; set; }
        public bool HasExited { get; private set; }
        public int AdvanceCalls { get; private set; }
        public TaskCompletionSource AdvanceStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<LiveHostReply> StartAsync(CancellationToken cancellationToken = default) =>
            FailStart
                ? Task.FromException<LiveHostReply>(new InvalidOperationException("controlled startup failure"))
                : Task.FromResult(new LiveHostReply(++_requestId, "captured", first));

        public void EnqueueAdvance(byte[] response) => _advanceResponses.Add(response);

        public async Task<LiveHostReply> AdvanceAsync(string runId, long absoluteDay, long completedSequence,
            CancellationToken cancellationToken = default)
        {
            AdvanceCalls++;
            AdvanceStarted.TrySetResult();
            if (HoldAdvance) return await _heldAdvance.Task;
            var index = Math.Min(AdvanceCalls - 1, _advanceResponses.Count - 1);
            return new LiveHostReply(++_requestId, "captured", _advanceResponses[index]);
        }

        public Task<LiveHostReply> StopAsync(string runId, long absoluteDay, long completedSequence,
            CancellationToken cancellationToken = default)
        {
            HasExited = true;
            return Task.FromResult(new LiveHostReply(++_requestId, "stopped", []));
        }

        public async ValueTask DisposeAsync()
        {
            HasExited = true;
            if (disposalTarget is not null)
            {
                await disposalTarget.DisposeAsync();
            }
        }

        public void ReleaseAdvance()
        {
            HoldAdvance = false;
            _heldAdvance.TrySetResult(new LiveHostReply(++_requestId, "captured", second));
        }
    }

    private static LiveHostProcessSession StartLongRunningChildSession()
    {
        var session = ControlledChildProcess.StartIgnoringStdinEof();
        Assert.That(session.HasExited, Is.False, "The controlled child must still be alive at test setup.");
        return session;
    }

    private static bool IsProcessAlive(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
