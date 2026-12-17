using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Headless")]
public sealed class MainWindowHeadlessTests
{
    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task StartupHub_CreatesBlankDraftAndAssignsRoomRolesThroughInspector()
    {
        using var temp = new TempDirectory();
        var recentPath = Path.Combine(temp.Path, "recent.dungeon.json");
        await File.WriteAllTextAsync(recentPath, "placeholder recent project");
        var recentStore = new FakeRecentProjectsStore(new[]
        {
            new RecentProjectEntry(recentPath, DateTimeOffset.UtcNow)
        });
        var viewModel = TestSupport.CreateViewModel(recentProjectsStore: recentStore);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Console.WriteLine("startup-blank: shown");

        Assert.That(window.WelcomeHub.IsVisible, Is.True);
        Assert.That(window.Canvas.IsEffectivelyVisible, Is.False);
        Assert.That(window.NewGeneratedButton.Name, Is.EqualTo("NewGeneratedDungeonButton"));
        Assert.That(window.NewBlankButton.Name, Is.EqualTo("NewBlankDungeonButton"));
        Assert.That(window.OpenExistingButton.Name, Is.EqualTo("OpenExistingProjectButton"));
        Assert.That(window.RecentProjectsPanel.Children.OfType<Button>().Single().Content?.ToString(), Is.EqualTo("recent"));

        await ClickAsync(window, window.NewBlankButton);
        Console.WriteLine("startup-blank: blank clicked");
        Assert.That(window.Title, Is.EqualTo("Dungeon Studio — Untitled *"));
        Assert.That(window.WelcomeHub.IsVisible, Is.False);
        Assert.That(window.Canvas.IsEffectivelyVisible, Is.True);
        Assert.That(viewModel.Document!.Rooms, Is.Empty);
        Assert.That(viewModel.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(viewModel.Scene!.Fills, Is.Empty);
        Assert.That(viewModel.IsDirty, Is.True);

        viewModel.CreateRoomFromCanvas(new PointCm(0, 0), new PointCm(500, 500));
        Console.WriteLine("startup-blank: room created");
        Assert.That(window.SetEntranceButton.IsEffectivelyEnabled, Is.True);
        Assert.That(window.SetEntranceButton.Command, Is.SameAs(viewModel.SetRoomEntranceCommand));
        window.SetEntranceButton.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.SetEntranceButton);
        Console.WriteLine("startup-blank: entrance assigned");
        var entranceId = viewModel.SelectedRoomId;
        Assert.That(viewModel.Document!.EntryRoomId, Is.EqualTo(entranceId));
        Assert.That(viewModel.Document.Rooms.Single(room => room.Id == entranceId).Role, Is.EqualTo(RoomRole.Entrance));

        viewModel.CreateRoomFromCanvas(new PointCm(1_000, 0), new PointCm(1_500, 500));
        await ClickAsync(window, window.SetExitButton);
        Console.WriteLine("startup-blank: exit assigned");
        var exitId = viewModel.SelectedRoomId;
        Assert.That(viewModel.Document!.ExitRoomId, Is.EqualTo(exitId));
        Assert.That(viewModel.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(viewModel.CanUndo, Is.True);

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Console.WriteLine("startup-blank: closed");
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task StartupHub_RecentProjectButtonRoutesThroughNormalProjectLoader()
    {
        using var temp = new TempDirectory();
        var recentPath = StudioViewModelTests.WriteGeneratedProject(temp.Path, 42);
        var recentStore = new FakeRecentProjectsStore(new[]
        {
            new RecentProjectEntry(recentPath, DateTimeOffset.UtcNow)
        });
        var viewModel = TestSupport.CreateViewModel(recentProjectsStore: recentStore);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var recentButton = window.RecentProjectsPanel.Children.OfType<Button>().Single();
        Assert.That(recentButton.Content?.ToString(), Is.EqualTo("42"));
        await ClickAsync(window, recentButton);

        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(42));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(window.WelcomeHub.IsVisible, Is.False);
        Assert.That(window.Canvas.IsEffectivelyVisible, Is.True);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task StartupHub_NewGeneratedDungeonUsesSeedAndHidesWelcomeScreen()
    {
        var viewModel = TestSupport.CreateViewModel();
        viewModel.Seed = "77";
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        await ClickAsync(window, window.NewGeneratedButton);

        Assert.That(window.Title, Is.EqualTo("Dungeon Studio — Untitled *"));
        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(77));
        Assert.That(viewModel.Document.Origin.GeneratorVersion, Is.EqualTo(SpatialNetworkDungeonGenerator.GeneratorVersion));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(DungeonValidator.Validate(viewModel.Document), Is.Empty);
        Assert.That(window.WelcomeHub.IsVisible, Is.False);
        Assert.That(window.Canvas.IsEffectivelyVisible, Is.True);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task FileRecentFilesMenuOpensProjectsAndClearsThePersistedList()
    {
        using var temp = new TempDirectory();
        var firstPath = StudioViewModelTests.WriteGeneratedProject(temp.Path, 41);
        var secondPath = StudioViewModelTests.WriteGeneratedProject(temp.Path, 42);
        var invalidPath = Path.Combine(temp.Path, "invalid.dungeon.json");
        await File.WriteAllTextAsync(invalidPath, "{\"schemaVersion\":999}");
        var store = new FakeRecentProjectsStore(new[]
        {
            new RecentProjectEntry(firstPath, DateTimeOffset.UtcNow.AddMinutes(-2)),
            new RecentProjectEntry(secondPath, DateTimeOffset.UtcNow.AddMinutes(-1)),
            new RecentProjectEntry(invalidPath, DateTimeOffset.UtcNow)
        });
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt
        {
            Choice = ReplaceProjectChoice.Discard
        }, recentProjectsStore: store);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var entries = window.RecentFilesMenuItem.Items.OfType<MenuItem>().ToArray();
        Assert.That(entries.Select(item => item.Header?.ToString()),
            Is.EqualTo(new[] { "invalid.dungeon", "42.dungeon", "41.dungeon", "Clear Recent Files" }));
        entries[1].RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        await Task.Yield();
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(42));
        Assert.That(window.Title, Is.EqualTo("Dungeon Studio — 42.dungeon"));

        var current = viewModel.Document;
        var title = window.Title;
        var invalidEntry = window.RecentFilesMenuItem.Items.OfType<MenuItem>()
            .Single(item => item.Header?.ToString() == "invalid.dungeon");
        invalidEntry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        await Task.Yield();
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document, Is.SameAs(current));
        Assert.That(window.Title, Is.EqualTo(title));

        var clear = window.RecentFilesMenuItem.Items.OfType<MenuItem>()
            .Single(item => item.Header?.ToString() == "Clear Recent Files");
        clear.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
        Assert.That(store.Load(), Is.Empty);
        Assert.That(window.RecentFilesMenuItem.Items.OfType<MenuItem>().Single().Header?.ToString(),
            Is.EqualTo("No recent files"));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task GenerationProfileSelector_RoutesLoopedProfileThroughTheActualGenerateCommand()
    {
        var viewModel = TestSupport.CreateViewModel();
        viewModel.Seed = "314";
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.GenerationProfileSelector.IsEffectivelyEnabled, Is.True);
        window.GenerationProfileSelector.SelectedItem = window.GenerationProfileSelector.Items
            .OfType<ComboBoxItem>().Single(item => Equals(item.Tag, DungeonGenerationProfile.Looped));
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Looped));

        await ClickAsync(window, window.NewGeneratedButton);

        Assert.That(viewModel.Document!.Origin.GeneratorId, Is.EqualTo(NetworkDungeonGenerator.LoopedGeneratorId));
        Assert.That(viewModel.Document.Origin.GeneratorVersion, Is.EqualTo(SpatialNetworkDungeonGenerator.GeneratorVersion));
        Assert.That(viewModel.Document.Connections.Count, Is.EqualTo(viewModel.Document.Rooms.Count));
        Assert.That(viewModel.Document.Connections.Count - viewModel.Document.Rooms.Count + 1, Is.EqualTo(1));
        Assert.That(DungeonValidator.Validate(viewModel.Document), Is.Empty);
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task LayoutProfileDescriptionsFollowSelectionAndAreAvailableOnFocusAndHover()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var expected = new Dictionary<DungeonGenerationProfile, string>
        {
            [DungeonGenerationProfile.Comb] = "An original comb-like layout with a main route and side branches.",
            [DungeonGenerationProfile.Branching] = "A connected branching layout with multiple paths and no graph cycles.",
            [DungeonGenerationProfile.Looped] = "A branching layout with one extra connection for an alternative route.",
            [DungeonGenerationProfile.Crypt] = "A purpose-driven crypt with a processional route through its mandatory Burial Chamber and optional side vaults."
        };
        Assert.That(viewModel.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Branching));
        Assert.That(window.GenerationProfileDescriptionText.Text, Is.EqualTo(expected[DungeonGenerationProfile.Branching]));

        var selectorPoint = window.GenerationProfileSelector.TranslatePoint(
            new Point(window.GenerationProfileSelector.Bounds.Width / 2, window.GenerationProfileSelector.Bounds.Height / 2), window);
        Assert.That(selectorPoint, Is.Not.Null);
        window.MouseMove(selectorPoint!.Value, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.GenerationProfileSelector.IsPointerOver, Is.True);
        Assert.That(ToolTip.GetTip(window.GenerationProfileSelector), Is.EqualTo(expected[DungeonGenerationProfile.Branching]));
        window.GenerationProfileSelector.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.GenerationProfileSelector.IsFocused, Is.True);

        foreach (var option in window.GenerationProfileSelector.Items.OfType<ComboBoxItem>())
        {
            var profile = (DungeonGenerationProfile)option.Tag!;
            Assert.That(ToolTip.GetTip(option), Is.EqualTo(expected[profile]), $"Dropdown tooltip for {profile}");
            window.GenerationProfileSelector.SelectedItem = option;
            Dispatcher.UIThread.RunJobs();
            Assert.That(viewModel.GenerationProfile, Is.EqualTo(profile));
            Assert.That(window.GenerationProfileDescriptionText.Text, Is.EqualTo(expected[profile]));
            Assert.That(ToolTip.GetTip(window.GenerationProfileSelector), Is.EqualTo(expected[profile]));
        }

        window.Close();
        Dispatcher.UIThread.RunJobs();
        await Task.CompletedTask;
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task CombProfileSelectorUsesTheLegacyVersionOneGenerator()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.GenerationProfileSelector.SelectedItem = window.GenerationProfileSelector.Items
            .OfType<ComboBoxItem>().Single(item => Equals(item.Tag, DungeonGenerationProfile.Comb));
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.NewGeneratedButton);
        Assert.That(viewModel.Document!.Origin.GeneratorId, Is.EqualTo(DungeonCombGenerator.GeneratorId));
        Assert.That(viewModel.Document.Origin.GeneratorVersion, Is.EqualTo(DungeonCombGenerator.GeneratorVersion));
        Assert.That(DungeonValidator.Validate(viewModel.Document), Is.Empty);
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task StartupHub_OpenExistingButtonUsesProductionFilePickerPort()
    {
        using var temp = new TempDirectory();
        var path = StudioViewModelTests.WriteGeneratedProject(temp.Path, 11);
        var picker = new FakePicker { OpenPath = path };
        var recent = new FakeRecentProjectsStore();
        var viewModel = TestSupport.CreateViewModel(picker, recentProjectsStore: recent);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        await ClickAsync(window, window.OpenExistingButton);

        Assert.That(picker.OpenCalls, Is.EqualTo(1));
        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(11));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(window.WelcomeHub.IsVisible, Is.False);
        Assert.That(recent.Load().Select(entry => entry.Path), Does.Contain(Path.GetFullPath(path)));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task MainWindow_BindingsSelectionCommandsAndFileRouting_WorkInMemory()
    {
        using var temp = new TempDirectory();
        var savedPath = Path.Combine(temp.Path, "headless.dungeon.json");
        var picker = new FakePicker { SavePath = savedPath };
        var prompt = new FakePrompt { Choice = ReplaceProjectChoice.Discard };
        var deletePrompt = new FakeEditorActionPrompt();
        var viewModel = TestSupport.CreateViewModel(picker, prompt, actionPrompt: deletePrompt);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.SeedBox.Text, Is.EqualTo("42"));
        Assert.That(window.ProjectText.Text, Does.Contain("No project open"));
        Assert.That(viewModel.HasDocument, Is.False);
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(viewModel.SaveCommand.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "File", "Save     ").Command, Is.SameAs(viewModel.SaveCommand));
        Assert.That(FindMenuItem(window, "File", "Save As...").Command, Is.SameAs(viewModel.SaveAsCommand));
        Assert.That(FindMenuItem(window, "File", "Save     ").Command!.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "File", "Save As...").Command!.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "Edit", "Undo").Command!.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "Edit", "Redo").Command!.CanExecute(null), Is.False);
        Assert.That(viewModel.SaveCommand.CanExecute(null), Is.False);
        Assert.That(viewModel.SaveAsCommand.CanExecute(null), Is.False);
        Assert.That(window.RegenerateButton.IsEffectivelyEnabled, Is.False);
        Assert.That(viewModel.UndoCommand.CanExecute(null), Is.False);
        Assert.That(viewModel.RedoCommand.CanExecute(null), Is.False);
        Assert.That(window.ApplyLabelButton.IsEffectivelyEnabled, Is.False);
        Assert.That(window.LabelBox.IsEnabled, Is.False);
        Assert.That(window.GenerateButton.IsEffectivelyEnabled, Is.True);

        window.SeedBox.Focus();
        window.SeedBox.Text = string.Empty;
        window.KeyTextInput("invalid");
        await ClickAsync(window, window.GenerateButton);
        Assert.That(viewModel.HasDocument, Is.False);
        Assert.That(viewModel.StatusIsError, Is.True);
        Assert.That(((SolidColorBrush)window.StatusText.Foreground!).Color, Is.EqualTo(Color.Parse(UiTheme.ErrorText)));

        window.SeedBox.Text = string.Empty;
        window.SeedBox.Focus();
        window.KeyTextInput("42");
        Assert.That(window.SeedBox.IsFocused, Is.True);
        Assert.That(viewModel.Seed, Is.EqualTo("42"));
        await ClickAsync(window, window.GenerateButton);
        Assert.That(((SolidColorBrush)window.StatusText.Foreground!).Color, Is.EqualTo(Color.Parse(UiTheme.SecondaryText)));

        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(42));
        Assert.That(viewModel.SaveCommand.CanExecute(null), Is.True);
        Assert.That(FindMenuItem(window, "File", "Save     ").Command!.CanExecute(null), Is.True);
        Assert.That(FindMenuItem(window, "File", "Save As...").Command!.CanExecute(null), Is.True);
        Assert.That(FindMenuItem(window, "Edit", "Undo").Command!.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "Edit", "Redo").Command!.CanExecute(null), Is.False);
        Assert.That(viewModel.SaveCommand.CanExecute(null), Is.True);
        Assert.That(viewModel.SaveAsCommand.CanExecute(null), Is.True);
        Assert.That(window.RegenerateButton.IsEffectivelyEnabled, Is.True);
        Assert.That(window.ProjectText.Text, Does.Contain("Unsaved changes"));
        Assert.That(window.Title, Does.EndWith("*"));

        var connectedRoom = viewModel.Document.Rooms.First(item => item.Role == RoomRole.Room);
        viewModel.SelectRoom(connectedRoom.Id);
        Assert.That(window.RoomInspectorSection.IsVisible, Is.True);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.False,
            "The passage Inspector must not remain visible alongside a selected room.");
        var connectedPassageButtons = window.RoomConnectionsPanel.Children.OfType<Button>().ToArray();
        Assert.That(connectedPassageButtons, Is.Not.Empty,
            "Connected passages remain selectable from the selected room Inspector.");
        Assert.That(connectedPassageButtons.Select(button => (string)button.Tag!),
            Is.EqualTo(viewModel.RoomConnectionOptions.Select(option => option.Id)));
        Assert.That(connectedPassageButtons.All(button => !button.Content!.ToString()!.Contains(connectedRoom.Id, StringComparison.Ordinal)), Is.True,
            "Normal passage labels hide internal room identities.");
        Assert.That(window.CorridorVerticesBox.Text, Is.Empty);
        Assert.That(window.PassageRoomADoorBox.Text, Is.Empty);
        viewModel.MapTool = EditorMapTool.EditVertices;
        Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.EditVertices));
        Assert.That(window.ToolButtons[EditorMapTool.EditVertices].IsChecked, Is.True);
        viewModel.MapTool = EditorMapTool.Select;
        Assert.That(window.ToolButtons[EditorMapTool.Select].IsChecked, Is.True);

        var entrance = viewModel.Document.Rooms.Single(item => item.Role == RoomRole.Entrance);
        viewModel.SelectRoom(entrance.Id);
        Assert.That(window.EntryReplacementSelect.IsEnabled, Is.True);
        Assert.That(viewModel.EntryReplacementOptions, Is.Not.Empty);
        Assert.That(viewModel.EntryReplacementOptions.All(option => !option.Label.Contains(option.Id, StringComparison.Ordinal)), Is.True,
            "Replacement room labels hide internal room identities.");
        var unchangedBeforeCanceledDelete = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document);
        window.EntryReplacementSelect.SelectedItem = viewModel.EntryReplacementOptions[0];
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.DeleteRoomButton.IsEffectivelyEnabled, Is.True);
        await ClickAsync(window, window.DeleteRoomButton);
        Assert.That(deletePrompt.Calls, Is.EqualTo(1));
        Assert.That(viewModel.Document.Rooms.Single(item => item.Role == RoomRole.Entrance).Id, Is.EqualTo(entrance.Id));
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document), Is.EqualTo(unchangedBeforeCanceledDelete));
        Assert.That(viewModel.IsDirty, Is.True);

        var room = viewModel.Document.Rooms.First(item => item.Role == RoomRole.Room);
        ClickMapRoom(window, viewModel.Scene!, room.Id);
        Assert.That(viewModel.SelectedRoomId, Is.EqualTo(room.Id));
        Assert.That(window.RoomInspectorText.Text, Does.Contain(room.DisplayLabel).And.Contain("Floor:"));
        Assert.That(window.RoomInspectorText.Text, Does.Not.Contain(room.Id));
        Assert.That(window.ApplyLabelButton.IsEffectivelyEnabled, Is.True);
        Assert.That(window.UseContentLabelButton.IsEffectivelyEnabled, Is.True);
        Assert.That(window.LabelBox.IsEnabled, Is.True);

        window.LabelBox.Focus();
        window.LabelBox.Text = "Headless Ember Vault";
        Assert.That(viewModel.LabelText, Is.EqualTo("Headless Ember Vault"));
        await ClickAsync(window, window.ApplyLabelButton);
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("Headless Ember Vault"));
        Assert.That(viewModel.UndoCommand.CanExecute(null), Is.True);
        Assert.That(viewModel.RedoCommand.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "Edit", "Undo").Command!.CanExecute(null), Is.True);
        Assert.That(FindMenuItem(window, "Edit", "Redo").Command!.CanExecute(null), Is.False);
        Assert.That(window.ProjectText.Text, Does.Contain("Unsaved changes"));

        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo(room.DisplayLabel));
        Assert.That(viewModel.RedoCommand.CanExecute(null), Is.True);
        Assert.That(FindMenuItem(window, "Edit", "Undo").Command!.CanExecute(null), Is.False);
        Assert.That(FindMenuItem(window, "Edit", "Redo").Command!.CanExecute(null), Is.True);
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("Headless Ember Vault"));

        await TestSupport.ExecuteAsync(viewModel.SaveAsCommand);
        Assert.That(picker.SaveCalls, Is.EqualTo(1));
        Assert.That(picker.LastSuggestedFileName, Is.EqualTo("Dungeon.dungeon.json"));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(window.ProjectText.Text, Does.Contain("Saved"));
        Assert.That(window.Title, Does.Not.EndWith("*"));
        Assert.That(viewModel.SaveCommand.CanExecute(null), Is.True);

        window.LabelBox.Text = "Temporary unsaved change";
        await ClickAsync(window, window.ApplyLabelButton);
        Assert.That(viewModel.IsDirty, Is.True);
        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        Assert.That(picker.SaveCalls, Is.EqualTo(1));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(window.ProjectText.Text, Does.Contain("Saved"));

        window.LabelBox.Text = "Discard this pending edit";
        await ClickAsync(window, window.ApplyLabelButton);
        Assert.That(viewModel.IsDirty, Is.True);
        picker.OpenPath = savedPath;
        await TestSupport.ExecuteAsync(viewModel.OpenCommand);

        Assert.That(prompt.Calls, Is.EqualTo(1));
        Assert.That(picker.OpenCalls, Is.EqualTo(1));
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("Temporary unsaved change"));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(window.ProjectText.Text, Does.Contain("Saved"));
        Assert.That(viewModel.UndoCommand.CanExecute(null), Is.False);
        Assert.That(window.LabelBox.IsEnabled, Is.False);
        Assert.That(window.ApplyLabelButton.IsEffectivelyEnabled, Is.False);
        Assert.That(window.UseContentLabelButton.IsEffectivelyEnabled, Is.False);
        Assert.That(window.RoomInspectorText.Text, Does.Contain("Select a room"));
        Assert.That(window.EmptyInspectorState.IsVisible, Is.True);
        Assert.That(window.RoomInspectorSection.IsVisible, Is.False);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.False);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task MapToolToolbarIsExclusiveAccessibleAndAllowsSelectionWhileCreateToolIsActive()
    {
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.GenerateButton);
        var splineToolConnection = viewModel.Document!.Connections.First();
        viewModel.SelectedPassageId = splineToolConnection.Id;
        if (!viewModel.CanEditSelectedSplineRoute)
            viewModel.SetSelectedPassageGeometryMode("Spline");
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.ToolButtons.Keys, Is.EquivalentTo(Enum.GetValues<EditorMapTool>()));
        Assert.That(window.ToolToolbar.Children.Count, Is.EqualTo(Enum.GetValues<EditorMapTool>().Length));
        Assert.That(BoundsInHost(window, window.ToolToolbar).X, Is.LessThan(BoundsInHost(window, window.Canvas).X),
            "The vertical tool rail belongs on the canvas's left side.");
        foreach (var tool in Enum.GetValues<EditorMapTool>())
        {
            var button = window.ToolButtons[tool];
            Assert.That(button.Width, Is.EqualTo(44));
            Assert.That(button.Height, Is.EqualTo(44));
            Assert.That(button.Focusable, Is.True);
            Assert.That(button.IsTabStop, Is.True);
            Assert.That(AutomationProperties.GetName(button), Is.EqualTo(tool switch
            {
                EditorMapTool.Select => "Select",
                EditorMapTool.CreateRoom => "Create room",
                EditorMapTool.MoveRoom => "Move room",
                EditorMapTool.ResizeRoom => "Resize room",
                EditorMapTool.EditVertices => "Edit shape / doors",
                EditorMapTool.ConnectRooms => "Connect rooms",
                EditorMapTool.EditCorridor => "Edit corridor path",
                EditorMapTool.EditSpline => "Edit Spline",
                _ => throw new ArgumentOutOfRangeException()
            }));
            Assert.That(AutomationProperties.GetHelpText(button), Is.Not.Empty);
            Assert.That(ToolTip.GetTip(button), Is.EqualTo(AutomationProperties.GetHelpText(button)));
            Assert.That(button.Content, Is.TypeOf<TextBlock>());
            Assert.That(((TextBlock)button.Content!).Text, Is.Not.Empty);
        }

        var stableFrames = window.ToolButtonFrames.ToDictionary(pair => pair.Key,
            pair => BoundsInHost(window, pair.Value));
        foreach (var tool in Enum.GetValues<EditorMapTool>())
        {
            window.ToolButtons[tool].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.That(viewModel.MapTool, Is.EqualTo(tool));
            Assert.That(window.Canvas.Tool, Is.EqualTo(tool));
            Assert.That(window.ToolButtons.Values.Count(button => button.IsChecked == true), Is.EqualTo(1));
            foreach (var (frameTool, frame) in window.ToolButtonFrames)
                AssertBoundsStable(window, frame, stableFrames[frameTool], $"Changing the active tool to {tool} must preserve toolbar frame {frameTool}.");
        }

        var selectButton = window.ToolButtons[EditorMapTool.Select];
        selectButton.Focus();
        Assert.That(selectButton.IsFocused, Is.True);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.ToolButtons[EditorMapTool.CreateRoom].IsFocused, Is.True,
            "Tab follows the vertical toolbar's visual tool order.");
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.CreateRoom),
            "Keyboard activation selects the focused tool.");
        Assert.That(window.ToolButtons.Values.Count(button => button.IsChecked == true), Is.EqualTo(1));
        window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.Select),
            "The existing Escape shortcut still returns to Select.");

        var rooms = viewModel.Document!.Rooms;
        var selectedRoom = rooms[0];
        var clickedRoom = rooms[1];
        viewModel.SelectRoom(selectedRoom.Id);
        viewModel.MapTool = EditorMapTool.CreateRoom;
        window.Canvas.FitToBounds();
        Dispatcher.UIThread.RunJobs();
        var selectedBefore = viewModel.Document.Rooms.Count;
        var interior = viewModel.Scene!.Labels.Single(label => label.RoomId == clickedRoom.Id).Center;
        var click = CanvasPoint(window, viewModel.Scene, interior);
        window.MouseDown(click, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(click, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.That(viewModel.SelectedRoomId, Is.EqualTo(clickedRoom.Id), "A room click selects it even while Create Room is active.");
        Assert.That(viewModel.Document.Rooms.Count, Is.EqualTo(selectedBefore), "Clicking an existing room must not start room creation.");
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task PassageInspectorAddsAndDeletesAnIndependentParallelPassage()
    {
        using var temp = new TempDirectory();
        var codec = new ProjectJsonCodec();
        var blank = new StudioProjectService(codec).CreateBlank();
        var floorId = blank.Floors.Single().Id;
        static PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
        {
            new PointCm(x, y), new PointCm(x + width, y), new PointCm(x + width, y + height), new PointCm(x, y + height)
        });
        var rooms = new[]
        {
            new RoomModel("ui-parallel-a", floorId, Rectangle(0, 0, 1_000, 4_000), RoomRole.Entrance,
                null, "studio.room/manual", new RoomContent("North Hall", Array.Empty<string>()), null),
            new RoomModel("ui-parallel-b", floorId, Rectangle(2_500, 0, 1_000, 4_000), RoomRole.Exit,
                null, "studio.room/manual", new RoomContent("South Hall", Array.Empty<string>()), null)
        };
        var draft = blank.WithEditingState(rooms, rooms[0].Id, rooms[1].Id,
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(),
            2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var session = new EditorSession(codec);
        Assert.That(session.Replace(session.Snapshot.Revision, draft, asSaved: true).Success, Is.True);
        var firstCommand = new CreateConnectionCommand(rooms[0].Id, rooms[1].Id,
            "ui-parallel-connection-1", "ui-parallel-corridor-1", "ui-parallel-door-1a", "ui-parallel-door-1b");
        var first = session.Apply(session.Snapshot.Revision, firstCommand);
        Assert.That(first.Success, Is.True, string.Join(Environment.NewLine, first.Diagnostics));
        var source = first.Value!.Document!;
        var editableCorridor = source.Corridors.Single(corridor => corridor.ConnectionId == firstCommand.ConnectionId)
            .WithGeometry(source.Corridors.Single(corridor => corridor.ConnectionId == firstCommand.ConnectionId).Polygon,
                CorridorRoute.Manual(Array.Empty<PointCm>()));
        source = source.WithEditingState(source.Rooms, source.EntryRoomId, source.ExitRoomId,
            source.Connections, source.Corridors.Select(corridor => corridor.Id == editableCorridor.Id ? editableCorridor : corridor),
            source.Doors, 3, "simple-polygon-single-floor/v1", source.DocumentState);
        var sourcePath = Path.Combine(temp.Path, "parallel-source.dungeon.json");
        File.WriteAllBytes(sourcePath, codec.WriteCanonical(source));

        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await viewModel.OpenPathAsync(sourcePath);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedPassageId, Is.Null,
            "Opening a project does not implicitly select whichever passage was created last.");
        Assert.That(window.DirectoryButtons.ContainsKey((DungeonDirectoryEntityKind.Room, rooms[0].Id)), Is.True,
            "The room directory exposes the document's stable room identity.");
        Assert.That(window.DirectoryButtons.ContainsKey((DungeonDirectoryEntityKind.Passage, firstCommand.ConnectionId)), Is.True,
            "The passage directory exposes the document's stable passage identity.");
        Assert.That(window.DirectoryButtons.Keys.Count(key => key.Kind == DungeonDirectoryEntityKind.Room),
            Is.EqualTo(viewModel.Document!.Rooms.Count), "Each explicit room appears once in the typed directory.");
        Assert.That(window.DirectoryButtons.Keys.Count(key => key.Kind == DungeonDirectoryEntityKind.Passage), Is.EqualTo(1),
            "Each explicit connection appears once in the typed directory.");
        var entranceDirectoryEntry = viewModel.RoomDirectoryEntries.Single(entry => entry.Id == rooms[0].Id);
        var exitDirectoryEntry = viewModel.RoomDirectoryEntries.Single(entry => entry.Id == rooms[1].Id);
        Assert.That(entranceDirectoryEntry.Label, Is.EqualTo("North Hall · Entrance"),
            "A named room keeps its display label and exposes its existing entrance role.");
        Assert.That(entranceDirectoryEntry.AccessibleName, Does.Contain("North Hall").And.Contain("role Entrance"));
        Assert.That(exitDirectoryEntry.Label, Is.EqualTo("South Hall · Exit"),
            "A named room keeps its display label and exposes its existing exit role.");
        Assert.That(exitDirectoryEntry.AccessibleName, Does.Contain("South Hall").And.Contain("role Exit"));
        viewModel.SelectRoom(rooms[0].Id);
        var initialPassageButton = window.RoomConnectionsPanel.Children.OfType<Button>()
            .Single(button => Equals(button.Tag, firstCommand.ConnectionId));
        Assert.That(initialPassageButton.Content!.ToString(), Does.Contain("Passage 01").And.Contain("South Hall"));
        Assert.That(initialPassageButton.Content!.ToString(), Does.Not.Contain(firstCommand.ConnectionId));
        await ClickAsync(window, initialPassageButton);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(firstCommand.ConnectionId));
        Assert.That(window.AddParallelPassageButton.IsEffectivelyEnabled, Is.True);
        var originalId = viewModel.SelectedPassageId!;

        await ClickAsync(window, window.AddParallelPassageButton);

        Assert.That(viewModel.Document!.Connections.Count, Is.EqualTo(2));
        var newConnection = viewModel.Document.Connections.Single(connection => connection.Id != originalId);
        Assert.That(window.DirectoryButtons.Keys.Count(key => key.Kind == DungeonDirectoryEntityKind.Passage), Is.EqualTo(2),
            "Adding an explicit connection refreshes the directory without creating duplicate entries.");
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(originalId),
            "Creating a passage preserves the user's current selection.");
        var parallelIds = viewModel.Document.Connections.Select(connection => connection.Id)
            .OrderBy(id => id, StringComparer.Ordinal).ToArray();
        for (var index = 0; index < parallelIds.Length; index++)
        {
            var directoryEntry = viewModel.PassageDirectoryEntries.Single(entry => entry.Id == parallelIds[index]);
            var cue = $"Parallel {index + 1} of {parallelIds.Length}";
            var passageOrdinal = "Passage " + (index + 1).ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(directoryEntry.Label, Does.Contain(passageOrdinal),
                "Passage display ordinals follow ConnectionId order and remain stable after save and reopen.");
            Assert.That(directoryEntry.Label, Does.Contain(cue).And.Contain("North Hall").And.Contain("South Hall"),
                "Parallel cues use ordinal connection identity while retaining both endpoint names.");
            Assert.That(AutomationProperties.GetName(window.DirectoryButtons[(DungeonDirectoryEntityKind.Passage, parallelIds[index])]),
                Is.EqualTo(directoryEntry.AccessibleName), "Accessibility names identify the exact passage and its endpoints.");
        }

        var canonicalBeforeDirectorySelection = codec.WriteCanonical(viewModel.Document);
        var dirtyBeforeDirectorySelection = viewModel.IsDirty;
        var undoBeforeDirectorySelection = viewModel.CanUndo;
        var newPassageButton = window.DirectoryButtons[(DungeonDirectoryEntityKind.Passage, newConnection.Id)];
        var directoryViewportCenter = new Point(window.Canvas.Bounds.Width / 2, window.Canvas.Bounds.Height / 2);
        window.Canvas.ZoomAt(directoryViewportCenter, 0.002 / window.Canvas.ZoomScale);
        var directorySelectionScale = window.Canvas.ZoomScale;
        var directorySelectionOffset = window.Canvas.ViewOffset;
        await ClickAsync(window, newPassageButton);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(newConnection.Id));
        Assert.That(window.Canvas.SelectedPassageId, Is.EqualTo(newConnection.Id));
        Assert.That(window.Canvas.ZoomScale, Is.EqualTo(directorySelectionScale),
            "Directory selection at low zoom does not refit the map.");
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(directorySelectionOffset),
            "Selecting a passage that is already visible does not move the camera.");
        Assert.That(viewModel.PassageInspectorText, Does.Contain("From: North Hall").And.Contain("To: South Hall"));
        var directorySelectedCorridor = viewModel.Document.Corridors.Single(corridor => corridor.ConnectionId == newConnection.Id);
        Assert.That(window.ConnectionIdentityText.Text, Is.EqualTo("Connection ID · " + newConnection.Id));
        Assert.That(window.CorridorIdentityText.Text, Is.EqualTo("Corridor ID · " + directorySelectedCorridor.Id));
        var directorySelectedDoors = viewModel.Document.Doors.Where(door => door.CorridorId == directorySelectedCorridor.Id).ToArray();
        var endpointADoor = directorySelectedDoors.Single(door => door.RoomId == rooms[0].Id);
        var endpointBDoor = directorySelectedDoors.Single(door => door.RoomId == rooms[1].Id);
        Assert.That(window.EndpointADoorIdentityText.Text,
            Is.EqualTo($"Door ID · {endpointADoor.Id}\nDefinition · {endpointADoor.DoorDefinitionId}"));
        Assert.That(window.EndpointBDoorIdentityText.Text,
            Is.EqualTo($"Door ID · {endpointBDoor.Id}\nDefinition · {endpointBDoor.DoorDefinitionId}"));
        Assert.That(codec.WriteCanonical(viewModel.Document), Is.EqualTo(canonicalBeforeDirectorySelection),
            "Directory selection is view-only and leaves canonical document bytes unchanged.");
        Assert.That(viewModel.IsDirty, Is.EqualTo(dirtyBeforeDirectorySelection));
        Assert.That(viewModel.CanUndo, Is.EqualTo(undoBeforeDirectorySelection));

        var sameSelectionPanStart = window.Canvas.TranslatePoint(new Point(50, 50), window);
        var sameSelectionPanEnd = window.Canvas.TranslatePoint(
            new Point(window.Canvas.Bounds.Width - 50, window.Canvas.Bounds.Height - 50), window);
        Assert.That(sameSelectionPanStart, Is.Not.Null);
        Assert.That(sameSelectionPanEnd, Is.Not.Null);
        window.MouseDown(sameSelectionPanStart!.Value, MouseButton.Middle, RawInputModifiers.None);
        window.MouseMove(sameSelectionPanEnd!.Value, RawInputModifiers.MiddleMouseButton);
        window.MouseUp(sameSelectionPanEnd.Value, MouseButton.Middle, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        var sameSelectionCorridor = viewModel.Document.Corridors.Single(corridor => corridor.ConnectionId == newConnection.Id);
        var sameSelectionPoints = sameSelectionCorridor.Polygon.Vertices.Select(window.Canvas.WorldToCanvasPoint).ToArray();
        Assert.That(sameSelectionPoints.Max(point => point.X) < 0 || sameSelectionPoints.Min(point => point.X) > window.Canvas.Bounds.Width
            || sameSelectionPoints.Max(point => point.Y) < 0 || sameSelectionPoints.Min(point => point.Y) > window.Canvas.Bounds.Height,
            Is.True, "The regression first pans the selected passage completely outside the viewport.");
        var panOffsetBeforeRepeatSelection = window.Canvas.ViewOffset;
        var repeatSelectionScale = window.Canvas.ZoomScale;
        await ClickAsync(window, newPassageButton);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(newConnection.Id));
        Assert.That(window.Canvas.ViewOffset, Is.Not.EqualTo(panOffsetBeforeRepeatSelection),
            "Reactivating the already selected Directory row still reveals its offscreen passage.");
        Assert.That(window.Canvas.ZoomScale, Is.EqualTo(repeatSelectionScale),
            "Revealing the already selected passage pans without changing zoom.");
        var repeatedSelectionPoints = sameSelectionCorridor.Polygon.Vertices.Select(window.Canvas.WorldToCanvasPoint).ToArray();
        Assert.That(repeatedSelectionPoints.Min(point => point.X), Is.GreaterThanOrEqualTo(15.9));
        Assert.That(repeatedSelectionPoints.Max(point => point.X), Is.LessThanOrEqualTo(window.Canvas.Bounds.Width - 15.9));
        Assert.That(repeatedSelectionPoints.Min(point => point.Y), Is.GreaterThanOrEqualTo(15.9));
        Assert.That(repeatedSelectionPoints.Max(point => point.Y), Is.LessThanOrEqualTo(window.Canvas.Bounds.Height - 15.9));

        var southHallButton = window.DirectoryButtons[(DungeonDirectoryEntityKind.Room, rooms[1].Id)];
        await ClickAsync(window, southHallButton);
        Assert.That(viewModel.SelectedRoomId, Is.EqualTo(rooms[1].Id));
        Assert.That(window.Canvas.SelectedRoomId, Is.EqualTo(rooms[1].Id));
        Assert.That(viewModel.RoomInspectorText, Does.Contain("South Hall"));

        var directoryPassageIds = viewModel.PassageDirectoryEntries.Select(entry => entry.Id).ToArray();
        Assert.That(directoryPassageIds, Is.EquivalentTo(parallelIds));
        viewModel.SelectedPassageId = directoryPassageIds[0];
        var firstPassageButton = window.DirectoryButtons[(DungeonDirectoryEntityKind.Passage, directoryPassageIds[0])];
        var secondPassageButton = window.DirectoryButtons[(DungeonDirectoryEntityKind.Passage, directoryPassageIds[1])];
        NavigationMethod? secondPassageFocusMethod = null;
        secondPassageButton.GotFocus += (_, e) => secondPassageFocusMethod = e.NavigationMethod;
        firstPassageButton.Focus();
        Dispatcher.UIThread.RunJobs();
        window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, "Down");
        Dispatcher.UIThread.RunJobs();
        Assert.That(secondPassageButton.IsFocused, Is.True, "Down moves keyboard focus within the passage directory.");
        Assert.That(secondPassageFocusMethod, Is.EqualTo(NavigationMethod.Directional),
            "Arrow focus is reported to Avalonia as keyboard navigation so its focus-visible treatment applies.");
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(directoryPassageIds[0]),
            "Arrow navigation changes focus without committing a new selection.");
        Assert.That(((SolidColorBrush)firstPassageButton.Background!).Color, Is.EqualTo(Color.Parse("#E8D9C2")),
            "The committed identity keeps its selected-row fill while focus moves elsewhere.");
        Assert.That(((SolidColorBrush)secondPassageButton.Background!).Color, Is.Not.EqualTo(Color.Parse("#E8D9C2")),
            "Keyboard focus does not masquerade as a committed selection.");

        var canonicalBeforeDirectoryDelete = codec.WriteCanonical(viewModel.Document);
        window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, "Delete");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(directoryPassageIds[0]));
        Assert.That(codec.WriteCanonical(viewModel.Document), Is.EqualTo(canonicalBeforeDirectoryDelete),
            "Delete from a focused directory row is consumed and cannot delete the map selection.");

        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, "Enter");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(directoryPassageIds[1]),
            "Enter commits the focused directory passage.");
        Assert.That(secondPassageButton.IsFocused, Is.True, "Enter keeps keyboard focus in the directory.");
        window.KeyPress(Key.Up, RawInputModifiers.None, PhysicalKey.ArrowUp, "Up");
        Dispatcher.UIThread.RunJobs();
        Assert.That(firstPassageButton.IsFocused, Is.True, "Up moves keyboard focus within the passage directory.");
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(directoryPassageIds[1]),
            "Up changes focus without replacing the committed passage.");
        window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(directoryPassageIds[0]),
            "Space commits the focused directory passage.");
        Assert.That(firstPassageButton.IsFocused, Is.True, "Space keeps keyboard focus in the directory.");

        viewModel.SelectRoom(rooms[0].Id);
        var passageLabels = viewModel.RoomConnectionOptions.Select(option => option.Label).ToArray();
        Assert.That(passageLabels.Any(label => label.Contains("Passage 01", StringComparison.Ordinal)), Is.True);
        Assert.That(passageLabels.Any(label => label.Contains("Passage 02", StringComparison.Ordinal)), Is.True);
        Assert.That(passageLabels.All(label => !label.Contains(originalId, StringComparison.Ordinal)
            && !label.Contains(newConnection.Id, StringComparison.Ordinal)), Is.True);
        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        var parallelReopenedViewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await parallelReopenedViewModel.OpenPathAsync(sourcePath);
        Assert.That(parallelReopenedViewModel.Document!.Connections.Select(connection => connection.Id)
            .OrderBy(id => id, StringComparer.Ordinal), Is.EqualTo(parallelIds),
            "The parallel passage identities survive a real save and reopen.");
        Assert.That(parallelReopenedViewModel.SelectedPassageId, Is.Null,
            "Navigation selection is not persisted into the reopened document.");
        Assert.That(parallelReopenedViewModel.PassageDirectoryEntries.Select(entry => entry.Label),
            Is.EquivalentTo(viewModel.PassageDirectoryEntries.Select(entry => entry.Label)),
            "Directory labels and ordinal parallel cues are stable after save and reopen.");
        for (var index = 0; index < parallelIds.Length; index++)
        {
            var reopenedEntry = parallelReopenedViewModel.PassageDirectoryEntries.Single(entry => entry.Id == parallelIds[index]);
            var passageOrdinal = "Passage " + (index + 1).ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
            var parallelCue = $"Parallel {index + 1} of {parallelIds.Length}";
            Assert.That(reopenedEntry.Label, Does.Contain(passageOrdinal).And.Contain(parallelCue),
                "The exact ConnectionId keeps its display ordinal and parallel cue after save and reopen.");
        }
        var existingCorridor = viewModel.Document.Corridors.Single(corridor => corridor.ConnectionId == originalId);
        var newCorridor = viewModel.Document.Corridors.Single(corridor => corridor.ConnectionId == newConnection.Id);
        Assert.That(PolygonGeometry.PolygonsTouchOrOverlap(existingCorridor.Polygon, newCorridor.Polygon), Is.False);

        var newClick = CenterlineClickPoint(viewModel.Document, newConnection);
        ClickMapWorldPoint(window, newClick);
        var newConnectionOrdinal = "Passage " + (Array.IndexOf(parallelIds, newConnection.Id) + 1)
            .ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(newConnection.Id),
            "Clicking the corridor selects that exact connection identity.");
        Assert.That(viewModel.SelectedRoomId, Is.Null);
        Assert.That(viewModel.PassageInspectorText, Does.Contain(newConnectionOrdinal)
            .And.Contain("From: North Hall").And.Contain("To: South Hall"));
        Assert.That(viewModel.PassageInspectorText, Does.Not.Contain(newConnection.Id));
        Assert.That(viewModel.PassageInspectorText, Does.Not.Contain(newCorridor.Id));
        var canvasCenter = new Point(window.Canvas.Bounds.Width / 2, window.Canvas.Bounds.Height / 2);
        window.Canvas.ZoomAt(canvasCenter, 0.002 / window.Canvas.ZoomScale);
        var lowZoomCandidates = SceneHitTest.PassageCandidatesAt(viewModel.Scene!, newClick.X, newClick.Y,
            9 / window.Canvas.ZoomScale);
        Assert.That(lowZoomCandidates, Is.EquivalentTo(new[] { originalId, newConnection.Id }),
            "At low zoom both close screen-space targets are offered for deterministic cycling.");
        ClickMapWorldPoint(window, newClick);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(newConnection.Id),
            "The closest passage is selected first when screen-space targets overlap.");
        ClickMapWorldPoint(window, newClick);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(originalId),
            "Repeated clicks cycle deterministic overlapping screen-space hit targets.");
        window.Canvas.ZoomAt(canvasCenter, 0.5 / window.Canvas.ZoomScale);
        var highZoomCandidates = SceneHitTest.PassageCandidatesAt(viewModel.Scene!, newClick.X, newClick.Y,
            9 / window.Canvas.ZoomScale);
        Assert.That(highZoomCandidates, Is.EqualTo(new[] { newConnection.Id }),
            "At high zoom the visible passage has an unambiguous hit target.");
        ClickMapWorldPoint(window, newClick);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(newConnection.Id));
        var originalClick = CenterlineClickPoint(viewModel.Document!, source.Connections.Single(item => item.Id == originalId));
        ClickMapWorldPoint(window, originalClick);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(originalId),
            "The other visible corridor remains directly selectable by its stable ID.");
        Assert.That(((SolidColorBrush)window.DirectoryButtons[(DungeonDirectoryEntityKind.Passage, originalId)].Background!).Color,
            Is.EqualTo(Color.Parse("#E8D9C2")), "Map selection highlights the exact matching directory identity.");
        Assert.That(((SolidColorBrush)window.DirectoryButtons[(DungeonDirectoryEntityKind.Passage, newConnection.Id)].Background!).Color,
            Is.Not.EqualTo(Color.Parse("#E8D9C2")), "A map selection clears the sibling passage highlight.");

        var newClickLocal = window.Canvas.WorldToCanvasPoint(newClick);
        var desiredMapClick = new Point(4, window.Canvas.Bounds.Height / 2);
        var panStart = window.Canvas.TranslatePoint(
            new Point(window.Canvas.Bounds.Width / 2, window.Canvas.Bounds.Height / 2), window);
        Assert.That(panStart, Is.Not.Null);
        var panEnd = panStart!.Value + (desiredMapClick - newClickLocal);
        window.MouseDown(panStart.Value, MouseButton.Middle, RawInputModifiers.None);
        window.MouseMove(panEnd, RawInputModifiers.MiddleMouseButton);
        window.MouseUp(panEnd, MouseButton.Middle, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        var partiallyVisiblePassage = newCorridor.Polygon.Vertices.Select(window.Canvas.WorldToCanvasPoint).ToArray();
        Assert.That(partiallyVisiblePassage.Min(point => point.X), Is.LessThan(0),
            "The map click regression places the target passage partially outside the viewport.");
        var offsetBeforeMapSelection = window.Canvas.ViewOffset;
        var scaleBeforeMapSelection = window.Canvas.ZoomScale;
        ClickMapWorldPoint(window, newClick);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(newConnection.Id));
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(offsetBeforeMapSelection),
            "Selecting a partially visible passage by map click never moves the point under the cursor.");
        Assert.That(window.Canvas.ZoomScale, Is.EqualTo(scaleBeforeMapSelection));

        viewModel.SelectedPassageId = originalId;
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(originalId));
        var deleteButton = window.DeletePassageButton;
        Assert.That(deleteButton.Command, Is.SameAs(viewModel.DeleteSelectedPassageCommand));
        Assert.That(deleteButton.Command!.CanExecute(deleteButton.CommandParameter), Is.True);
        deleteButton.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        Assert.That(deleteButton.Focus(), Is.True, "The selected passage's Delete button must accept keyboard focus.");
        Dispatcher.UIThread.RunJobs();
        var deleteClicked = false;
        void ObserveDeleteClick(object? sender, Avalonia.Interactivity.RoutedEventArgs args) => deleteClicked = true;
        deleteButton.Click += ObserveDeleteClick;
        try
        {
            window.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            window.KeyRelease(Key.Space, RawInputModifiers.None, PhysicalKey.Space, " ");
            Dispatcher.UIThread.RunJobs();
        }
        finally { deleteButton.Click -= ObserveDeleteClick; }
        Assert.That(deleteClicked, Is.True, "The focused Delete button must raise Click.");
        Assert.That(viewModel.StatusIsError, Is.False,
            $"Delete was rejected for {originalId}: {viewModel.StatusText}; {string.Join(", ", viewModel.StatusDiagnostics.Select(diagnostic => diagnostic.Code))}");
        Assert.That(viewModel.StatusText, Does.Contain(originalId).And.Contain("deleted"));
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id), Is.EquivalentTo(new[] { newConnection.Id }));
        Assert.That(viewModel.Document.Corridors.Select(corridor => corridor.ConnectionId), Is.EquivalentTo(new[] { newConnection.Id }));
        Assert.That(viewModel.Document.Doors.All(door => door.CorridorId == newCorridor.Id), Is.True);
        Assert.That(viewModel.SelectedPassageId, Is.Null);
        viewModel.SelectRoom(rooms[0].Id);
        var remainingConnectionId = viewModel.Document.Connections.Single().Id;
        var remainingOrdinal = viewModel.Document.Connections.OrderBy(connection => connection.Id, StringComparer.Ordinal)
            .Select((connection, index) => (connection.Id, Ordinal: index + 1))
            .Single(item => item.Id == remainingConnectionId).Ordinal;
        Assert.That(viewModel.RoomConnectionOptions.Select(option => option.Label),
            Is.EqualTo(new[] { $"Passage {remainingOrdinal:D2} → South Hall" }),
            "Deleting a passage keeps the remaining identity's canonical ConnectionId ordinal.");
        Assert.That(viewModel.StatusText, Does.Contain(originalId).And.Contain("deleted"),
            "The UI confirms which of two visually similar parallel passages was removed.");
        viewModel.Undo();
        Assert.That(viewModel.Document!.Connections.Count, Is.EqualTo(2));
        var ordinalsAfterUndo = viewModel.Document.Connections.OrderBy(connection => connection.Id, StringComparer.Ordinal)
            .Select((connection, index) => (connection.Id, Ordinal: index + 1))
            .ToDictionary(item => item.Id, item => item.Ordinal, StringComparer.Ordinal);
        foreach (var option in viewModel.RoomConnectionOptions)
        {
            Assert.That(option.Label,
                Is.EqualTo($"Passage {ordinalsAfterUndo[option.Id]:D2} → South Hall"),
                "Undo keeps the same display ordinal attached to each ConnectionId.");
        }
        Assert.That(viewModel.RoomConnectionOptions.Select(option => option.Label),
            Is.EquivalentTo(new[] { "Passage 01 → South Hall", "Passage 02 → South Hall" }));
        viewModel.Redo();
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id), Is.EquivalentTo(new[] { newConnection.Id }));
        Assert.That(viewModel.RoomConnectionOptions.Select(option => option.Label),
            Is.EqualTo(new[] { "Passage 01 → South Hall" }),
            "Redo restores the post-delete label ordering.");
        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        var buttonReopenedViewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await buttonReopenedViewModel.OpenPathAsync(sourcePath);
        Assert.That(buttonReopenedViewModel.Document!.Connections.Select(connection => connection.Id),
            Is.EqualTo(new[] { newConnection.Id }), "The inspector button deletion survives save and reopen.");
        buttonReopenedViewModel.SelectRoom(rooms[0].Id);
        Assert.That(buttonReopenedViewModel.RoomConnectionOptions.Select(option => option.Label),
            Is.EqualTo(new[] { "Passage 01 → South Hall" }),
            "The friendly passage label is deterministic after save and reopen.");

        viewModel.Undo();
        Assert.That(viewModel.Document!.Connections.Count, Is.EqualTo(2));
        viewModel.SelectedPassageId = originalId;
        window.Canvas.Focus();
        window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, "Delete");
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id), Is.EquivalentTo(new[] { newConnection.Id }),
            "Delete removes the selected passage identity, even when a parallel sibling remains.");
        Assert.That(viewModel.StatusText, Does.Contain(originalId).And.Contain("deleted"));
        viewModel.Undo();
        Assert.That(viewModel.Document!.Connections.Count, Is.EqualTo(2));
        viewModel.Redo();
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id), Is.EquivalentTo(new[] { newConnection.Id }));
        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        var keyReopenedViewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await keyReopenedViewModel.OpenPathAsync(sourcePath);
        Assert.That(keyReopenedViewModel.Document!.Connections.Select(connection => connection.Id),
            Is.EqualTo(new[] { newConnection.Id }), "Delete-key removal survives save and reopen.");
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task SwitchingSplinePathsWithoutSelectedAnchorsRefreshesTheMatchingAnchorInspector()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.GenerateButton);
        var passageIds = viewModel.Document!.Connections.OrderBy(connection => connection.Id, StringComparer.Ordinal)
            .Take(2).Select(connection => connection.Id).ToArray();
        Assert.That(passageIds, Has.Length.EqualTo(2));
        var firstConnectionId = passageIds[0];
        var secondConnectionId = passageIds[1];
        var firstAnchors = new[]
        {
            new SplineAnchorPoint(firstConnectionId, 0, new PointHalfCm(0, 0)),
            new SplineAnchorPoint(firstConnectionId, 1, new PointHalfCm(500, 200)),
            new SplineAnchorPoint(firstConnectionId, 2, new PointHalfCm(1_000, 0))
        };
        var secondAnchors = new[]
        {
            new SplineAnchorPoint(secondConnectionId, 0, new PointHalfCm(2_000, 0)),
            new SplineAnchorPoint(secondConnectionId, 1, new PointHalfCm(2_500, 200)),
            new SplineAnchorPoint(secondConnectionId, 2, new PointHalfCm(3_000, 300)),
            new SplineAnchorPoint(secondConnectionId, 3, new PointHalfCm(3_500, 0))
        };
        var scene = new MapScene("#ffffff", "#cccccc", Array.Empty<PolygonPaint>(),
            Array.Empty<WallStroke>(), Array.Empty<DoorGlyph>(), Array.Empty<RoomLabel>(),
            -1_000, -1_000, 4_000, 1_000, splineAnchorPoints: firstAnchors.Concat(secondAnchors),
            splineCenterlines: new[]
            {
                new SplineCenterlinePath(firstConnectionId, new[]
                {
                    new PointHalfCm(0, 0), new PointHalfCm(1_000, 0)
                }, true, false, 200, "#8c6b47"),
                new SplineCenterlinePath(secondConnectionId, new[]
                {
                    new PointHalfCm(2_000, 0), new PointHalfCm(3_500, 0)
                }, true, false, 200, "#8c6b47")
            });
        viewModel.SelectedPassageId = firstConnectionId;
        window.Canvas.SetScene(scene, null, firstConnectionId, fit: true);
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.Null);

        viewModel.SelectedPassageId = secondConnectionId;

        Assert.That(window.Canvas.SelectedPassageId, Is.EqualTo(secondConnectionId));
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.Null,
            "The regression switches between passages without first selecting an anchor.");
        Assert.That(window.Canvas.SelectedSplineAnchors.Select(anchor => anchor.ConnectionId).Distinct(),
            Is.EqualTo(new[] { secondConnectionId }));
        static string HalfCm(int value) => (value / 2d).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        static string AnchorLabel(SplineAnchorPoint anchor, int count) =>
            $"Point {anchor.AnchorIndex + 1}  ·  X {HalfCm(anchor.Position.X2)}  ·  Y {HalfCm(anchor.Position.Y2)}"
            + (anchor.AnchorIndex == 0 || anchor.AnchorIndex == count - 1 ? " · portal endpoint" : string.Empty);
        Assert.That(window.SplineAnchorListPanel.Children.OfType<Button>().Select(button => button.Content?.ToString()),
            Is.EqualTo(secondAnchors.Select(anchor => AnchorLabel(anchor, secondAnchors.Length))),
            "The Inspector anchor list refreshes only after Canvas selection has switched to the second spline.");
        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task SplinePassageInspectorShowsSupportedControlsAndSeparatesOrthogonalEditing()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineDocument();
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "spline.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(document));

        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        Assert.That(viewModel.HasDocument, Is.True, viewModel.StatusText);
        viewModel.SelectedPassageId = connectionId;

        var corridor = document.Corridors.Single(item => item.ConnectionId == connectionId);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.That(viewModel.PassageInspectorText, Does.Contain("Route: Spline").And.Contain("2 cubic spline spans"));
        Assert.That(viewModel.PassageInspectorText, Does.Contain("drag a blue spline control point"));
        Assert.That(viewModel.CanEditSelectedPassage, Is.True, "The selected spline passage remains a valid passage selection.");
        Assert.That(viewModel.CanEditSelectedCorridorPath, Is.False,
            "The orthogonal route command is not available for a spline route.");
        Assert.That(viewModel.CanEditSelectedPassageGeometry, Is.False);
        Assert.That(viewModel.CanEditSelectedOrthogonalPath, Is.False);
        Assert.That(window.CorridorVerticesBox.IsEffectivelyEnabled, Is.False);
        Assert.That(window.PassageRoomADoorBox.IsEffectivelyEnabled, Is.False);
        Assert.That(window.ApplyPassageGeometryButton.IsEffectivelyEnabled, Is.False);
        Assert.That(window.EditPassagePortalButton.IsEffectivelyEnabled, Is.True);
        Assert.That(window.PassageRouteBendsBox.IsEffectivelyEnabled, Is.False);
        Assert.That(window.PreviewPassageRouteButton.IsEffectivelyEnabled, Is.False);
        Assert.That(window.PassageOrthogonalRoutePanel.IsVisible, Is.False,
            "Orthogonal-only Inspector controls are removed from the spline editing context.");
        Assert.That(window.PassageModeSelector.SelectedItem, Is.EqualTo("Spline"));
        Assert.That(window.PassageModeSelector.IsEffectivelyEnabled, Is.True);
        Assert.That(window.EditPassagePathButton.IsVisible, Is.False,
            "Orthogonal path editing is not offered for a spline passage.");
        Assert.That(window.ToolButtonFrames[EditorMapTool.EditSpline].IsVisible, Is.True,
            "A selected spline exposes its contextual Edit Spline tool.");
        Assert.That(window.ToolButtons[EditorMapTool.EditSpline].IsChecked, Is.False,
            "Spline selection keeps ordinary map selection active until the user chooses Edit Spline.");
        Assert.That(window.SplineAnchorListPanel.Children, Has.Count.EqualTo(3));
        Assert.That(viewModel.Scene!.Fills.Single(fill => fill.OwnerId == corridor.Id).Points,
            Is.EqualTo(corridor.Polygon.Vertices), "The map continues to draw the authoritative curved footprint.");
        Assert.That(viewModel.Scene.CorridorPathHandles, Is.Empty,
            "Spline controls are not presented as orthogonal path handles.");
        Assert.That(viewModel.Scene.SplineControlHandles, Has.Count.EqualTo(4));
        Assert.That(viewModel.Scene.SplineAnchorPoints, Has.Count.EqualTo(3));
        Assert.That(viewModel.Scene.Doors.Where(door => door.ConnectionId == connectionId).All(door => door.CanMoveHandle), Is.True,
            "Spline portal handles expose the now-supported relocation path.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task PassageInspectorCommitsExplicitSplineModeWithoutPreviewAndPersists()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineConvertibleDocument(manualRoute: true);
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "spline-conversion.dungeon.json");
        var originalBytes = codec.WriteCanonical(document);
        await File.WriteAllBytesAsync(path, originalBytes);

        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        viewModel.SelectedPassageId = connectionId;
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.That(viewModel.PassageInspectorText, Does.Contain("Route: Manual"));
        Assert.That(window.PassageModeSelector.SelectedItem, Is.EqualTo("Straight"),
            "A zero-bend manual route is shown as Straight until the user chooses Orthogonal explicitly.");
        Assert.That(ToolTip.GetTip(window.PassageModeSelector)?.ToString(),
            Does.Contain("replaces its controls").And.Contain("Undo restores"),
            "Mode selection makes spline-control replacement explicit and undoable.");
        window.PassageModeSelector.SelectedItem = "Spline";
        Dispatcher.UIThread.RunJobs();
        var converted = viewModel.Document!;
        var convertedBytes = codec.WriteForEditor(converted);
        Assert.That(convertedBytes, Is.Not.EqualTo(originalBytes),
            "Selecting Spline commits the validated conversion directly without a Preview/Apply step.");
        Assert.That(converted.SchemaVersion, Is.EqualTo(5));
        Assert.That(converted.DocumentState, Is.EqualTo(DungeonDocumentState.Draft),
            "The first manual spline command creates a versioned authoring Draft.");
        Assert.That(DungeonValidator.ValidateForSimulation(converted), Is.Not.Empty,
            "A physically valid Draft still requires explicit promotion for simulation use.");
        Assert.That(converted.Corridors.Single(item => item.ConnectionId == connectionId).Route.Mode,
            Is.EqualTo(CorridorRouteMode.Spline));
        Assert.That(viewModel.PassageInspectorText, Does.Contain("Route: Spline"));
        Assert.That(window.PassageModeSelector.SelectedItem, Is.EqualTo("Spline"));
        Assert.That(viewModel.CanUndo, Is.True);

        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        var reopenedViewModel = TestSupport.CreateViewModel();
        await reopenedViewModel.OpenPathAsync(path);
        Assert.That(codec.WriteForEditor(reopenedViewModel.Document!), Is.EqualTo(convertedBytes),
            "The applied spline controls and physical polygon survive canonical save and reopen.");
        Assert.That(DungeonValidator.Validate(reopenedViewModel.Document!), Is.Empty);

        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes),
            "Undo restores the exact orthogonal project that preceded explicit conversion.");
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(convertedBytes));

        await ClickAsync(window, window.ToolButtons[EditorMapTool.EditSpline]);
        var firstAnchor = viewModel.Scene!.SplineAnchorPoints.Single(item => item.AnchorIndex == 0);
        var firstAnchorPoint = CanvasPoint(window, viewModel.Scene, firstAnchor.Position);
        window.MouseDown(firstAnchorPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(firstAnchorPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(0));
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.True,
            "The first portal endpoint can be selected as the target for adding after it.");
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False,
            "A mandatory portal endpoint cannot be removed.");
        window.PassageModeSelector.SelectedItem = "Straight";
        Dispatcher.UIThread.RunJobs();
        var straight = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId);
        Assert.That(straight.Route.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(straight.Route.Bends, Is.Empty);
        Assert.That(window.PassageModeSelector.SelectedItem, Is.EqualTo("Straight"));
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.Null,
            "Changing a selected passage away from Spline clears stale anchor selection.");
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.False);
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False);
        Assert.That(window.SplinePointEditingPanel.IsVisible, Is.False);
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty,
            "Straight conversion materializes and validates the physical passage.");
        var straightBytes = codec.WriteForEditor(viewModel.Document!);

        window.PassageModeSelector.SelectedItem = "Orthogonal";
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.PassageModeSelector.SelectedItem, Is.EqualTo("Orthogonal"),
            "A straight path is also a valid orthogonal path with no bends.");
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(straightBytes),
            "Changing the label to Orthogonal does not rewrite an already straight physical route.");

        window.PassageModeSelector.SelectedItem = "Spline";
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route.Mode,
            Is.EqualTo(CorridorRouteMode.Spline));
        Assert.That(window.PassageModeSelector.SelectedItem, Is.EqualTo("Spline"));
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task SplinePortalHandleDragPreviewsCommitsAndSupportsExactUndoRedo()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineDocument();
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "spline-portal-drag.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(document));
        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        Assert.That(viewModel.HasDocument, Is.True, viewModel.StatusText);
        viewModel.SelectedPassageId = connectionId;
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.EditPassagePortalButton);
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.EditVertices));
        window.Canvas.FitToBounds();

        var original = viewModel.Document!;
        var originalBytes = codec.WriteCanonical(original);
        var connection = original.Connections.Single(item => item.Id == connectionId);
        var corridor = original.Corridors.Single(item => item.ConnectionId == connectionId);
        var door = original.Doors.Single(item => item.CorridorId == corridor.Id && item.RoomId == connection.FromRoomId);
        var center = new PointCm((door.A.X + door.B.X) / 2, (door.A.Y + door.B.Y) / 2);
        var vertical = door.A.X == door.B.X;
        PointCm target = center;
        OperationResult<DungeonDocument>? validCandidate = null;
        for (var step = 50; step <= 500 && validCandidate == null; step += 50)
        foreach (var direction in new[] { 1, -1 })
        {
            target = vertical ? new PointCm(center.X, center.Y + step * direction)
                : new PointCm(center.X + step * direction, center.Y);
            var candidate = EditorCommandPreview.Apply(original,
                new RelocatePortalCommand(connectionId, door.Id, target));
            if (candidate.Success && candidate.Value != null
                && candidate.Value.Doors.Single(item => item.Id == door.Id).A != door.A)
            {
                validCandidate = candidate;
                break;
            }
        }
        Assert.That(validCandidate, Is.Not.Null, "The spline fixture has at least one nearby valid relocation on its current wall.");

        var startScreen = CanvasPoint(window, viewModel.Scene!, center);
        var targetScreen = CanvasPoint(window, viewModel.Scene!, target);
        window.MouseDown(startScreen, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(targetScreen, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        var preview = window.Canvas.ActiveGeometryPreview;
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.IsBlocked, Is.False, preview.Message);
        Assert.That(preview.Candidate.Corridors.Single(item => item.ConnectionId == connectionId).Route.Mode,
            Is.EqualTo(CorridorRouteMode.Spline));
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes),
            "Spline portal dragging previews the adapted route without mutating the document.");

        window.MouseUp(targetScreen, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        var committed = viewModel.Document!;
        var movedRoute = committed.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        Assert.That(committed.Doors.Single(item => item.Id == door.Id).A, Is.Not.EqualTo(door.A));
        Assert.That(movedRoute.SplineSegments[0].Start, Is.Not.EqualTo(corridor.Route.SplineSegments[0].Start));
        Assert.That(movedRoute.SplineSegments[0].Control1, Is.Not.EqualTo(corridor.Route.SplineSegments[0].Control1));
        Assert.That(movedRoute.SplineSegments[0].Control2, Is.EqualTo(corridor.Route.SplineSegments[0].Control2));
        Assert.That(movedRoute.SplineSegments.Skip(1).SelectMany(SegmentPoints),
            Is.EqualTo(corridor.Route.SplineSegments.Skip(1).SelectMany(SegmentPoints)),
            "Portal relocation preserves every nonendpoint authored control point.");
        Assert.That(DungeonValidator.Validate(committed), Is.Empty);
        var committedBytes = codec.WriteCanonical(committed);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(committedBytes));

        window.Close();
        Dispatcher.UIThread.RunJobs();

        static IEnumerable<PointHalfCm> SegmentPoints(CubicBezierSegment segment) =>
            new[] { segment.Start, segment.Control1, segment.Control2, segment.End };
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task SplineControlDragPreviewsCommitsAndSupportsExactUndoRedo()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineDocument();
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "spline-control-drag.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(document));

        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        viewModel.SelectedPassageId = connectionId;
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.ToolButtons[EditorMapTool.EditSpline]);
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.EditSpline));
        window.Canvas.FitToBounds();

        var original = viewModel.Document!;
        var originalBytes = codec.WriteCanonical(original);
        var scene = viewModel.Scene!;
        var originalCenterline = scene.SplineCenterlines.Single(item => item.ConnectionId == connectionId);
        Assert.That(originalCenterline.Points.Count, Is.GreaterThan(2), "Edit Spline exposes the complete route centerline.");
        var control = scene.SplineControlHandles.Single(handle => handle.SpanIndex == 0 && handle.ControlPointIndex == 1);
        var span = original.Corridors.Single(item => item.ConnectionId == connectionId).Route.SplineSegments[0];
        var deltaX2 = Math.Sign(span.Control1.X2 - span.Start.X2) * 200;
        var deltaY2 = Math.Sign(span.Control1.Y2 - span.Start.Y2) * 200;
        var target = new PointHalfCm(control.Position.X2 + deltaX2, control.Position.Y2 + deltaY2);
        var requestedCommand = new MoveSplineControlPointCommand(connectionId, control.SpanIndex,
            control.ControlPointIndex, deltaX2, deltaY2);
        var expected = EditorCommandPreview.Apply(original, requestedCommand);
        Assert.That(expected.Success, Is.True, string.Join(Environment.NewLine, expected.Diagnostics));
        var releaseDeltaX2 = deltaX2 + Math.Sign(deltaX2) * 100;
        var releaseDeltaY2 = deltaY2 + Math.Sign(deltaY2) * 100;
        var expectedRelease = EditorCommandPreview.Apply(original, new MoveSplineControlPointCommand(
            connectionId, control.SpanIndex, control.ControlPointIndex, releaseDeltaX2, releaseDeltaY2));
        Assert.That(expectedRelease.Success, Is.True, string.Join(Environment.NewLine, expectedRelease.Diagnostics));

        var viewOffset = window.Canvas.ViewOffset;
        var startScreen = CanvasPoint(window, scene, control.Position);
        var targetScreen = CanvasPoint(window, scene, target);
        var releaseTarget = new PointHalfCm(control.Position.X2 + releaseDeltaX2,
            control.Position.Y2 + releaseDeltaY2);
        var releaseScreen = CanvasPoint(window, scene, releaseTarget);
        window.MouseDown(startScreen, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(targetScreen, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        var preview = window.Canvas.ActiveGeometryPreview;
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.IsBlocked, Is.False, preview.Message);
        Assert.That(preview.Command, Is.TypeOf<MoveSplineControlPointCommand>());
        Assert.That(preview.Candidate.Corridors.Single(item => item.ConnectionId == connectionId)
            .Route.SplineSegments[0].Control1, Is.Not.EqualTo(span.Control1));
        var liveCenterline = preview.Scene.SplineCenterlines.Single(item => item.ConnectionId == connectionId);
        Assert.That(liveCenterline.Points, Is.Not.EqualTo(originalCenterline.Points),
            "Moving a tangent changes the complete centerline before mouse release.");
        Assert.That(liveCenterline.HasReliableFootprint, Is.True,
            "A materializable live route shows its current footprint in the candidate scene.");
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes),
            "Pointer movement previews the route without mutating the document.");
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(viewOffset), "Left-button control editing never pans the map.");

        window.MouseMove(releaseScreen, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        var finalPreviewCenterline = window.Canvas.ActiveGeometryPreview!.Scene.SplineCenterlines
            .Single(item => item.ConnectionId == connectionId).Points.ToArray();
        window.MouseUp(releaseScreen, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        var committedBytes = codec.WriteForEditor(viewModel.Document!);
        Assert.That(committedBytes, Is.Not.EqualTo(originalBytes));
        var authoringExpected = EditorCommandPreview.ApplyForAuthoring(original,
            new MoveSplineControlPointCommand(connectionId, control.SpanIndex,
                control.ControlPointIndex, releaseDeltaX2, releaseDeltaY2));
        Assert.That(authoringExpected.Success, Is.True, string.Join(Environment.NewLine, authoringExpected.Diagnostics));
        Assert.That(committedBytes, Is.EqualTo(codec.WriteForEditor(authoringExpected.Value!)),
            "The final pointer position determines the committed spline control position.");
        Assert.That(viewModel.Scene!.SplineCenterlines.Single(item => item.ConnectionId == connectionId).Points,
            Is.EqualTo(finalPreviewCenterline),
            "The committed render is identical to the complete live centerline shown before release.");
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty);
        Assert.That(viewModel.CanUndo, Is.True);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(originalBytes));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(committedBytes));

        var beforeBlockedEdit = codec.WriteForEditor(viewModel.Document!);
        var blockedPreview = viewModel.PreviewGeometryEditFromCanvas(new MoveSplineControlPointCommand(
            connectionId, 0, 1, int.MaxValue, int.MaxValue));
        Assert.That(blockedPreview, Is.Not.Null);
        Assert.That(blockedPreview!.IsBlocked, Is.True, "An out-of-range control movement produces a blocked preview.");
        viewModel.CommitGeometryEditFromCanvas(blockedPreview);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(beforeBlockedEdit),
            "A rejected control edit leaves canonical document state unchanged.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task SplineAnchorInspectorSelectsAddsAfterRemovesAndPersistsThroughUndoRedo()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineDocument();
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "spline-anchor-editing.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(document));
        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        viewModel.SelectedPassageId = connectionId;
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.Select));

        Assert.That(window.AddSplinePointButton.IsVisible, Is.True);
        Assert.That(window.AddSplinePointButton.Content, Is.EqualTo("Add point after"));
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.False,
            "No point action is available until the user selects an anchor.");
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False);
        Assert.That(window.SplineActionAvailabilityText.Text, Does.Contain("Select an anchor"),
            "Disabled spline actions explain the next selection step in visible text.");

        var sourceRoute = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        var sourceAnchors = viewModel.Scene!.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId)
            .OrderBy(item => item.AnchorIndex).ToArray();
        var initialBytes = codec.WriteForEditor(viewModel.Document!);
        for (var anchorIndex = 0; anchorIndex < sourceAnchors.Length; anchorIndex++)
        {
            await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[anchorIndex]!);
            Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(anchorIndex),
                $"Inspector selection consistently reaches anchor {anchorIndex + 1}.");
            Assert.That(window.AddSplinePointButton.IsEnabled, Is.EqualTo(anchorIndex < sourceAnchors.Length - 1),
                $"Add is available exactly when anchor {anchorIndex + 1} has an outgoing span.");
            Assert.That(window.RemoveSplinePointButton.IsEnabled,
                Is.EqualTo(anchorIndex > 0 && anchorIndex < sourceAnchors.Length - 1),
                $"Only intermediate anchor {anchorIndex + 1} can be removed.");
        }
        await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[0]!);
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(0));
        Assert.That(window.Canvas.SelectedSplineAnchorOutgoingSpanIndex, Is.EqualTo(0));
        Assert.That(window.SplineAnchorDetailsText.Text, Does.Contain("Point 1 of 3")
            .And.Contain("portal endpoint (fixed)").And.Contain("Outgoing tangent handle"));
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.True);
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False);
        Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.Select),
            "Inspector selection and numeric editing are available without the canvas tool.");
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(initialBytes),
            "Selecting an Inspector row never inserts or edits a point.");

        await ClickAsync(window, window.AddSplinePointButton);
        Assert.That(viewModel.StatusText, Does.Contain("Spline control point added")
            .And.Not.Contain("physically validated"),
            "The success feedback does not imply physical validation for a permissive authoring command.");
        var afterEndpointInsert = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        Assert.That(afterEndpointInsert.SplineSegments, Has.Count.EqualTo(sourceRoute.SplineSegments.Count + 1));
        Assert.That(afterEndpointInsert.SplineSegments[0].Start, Is.EqualTo(sourceRoute.SplineSegments[0].Start),
            "The first portal endpoint remains fixed when adding after it.");
        Assert.That(afterEndpointInsert.SplineSegments[^1].End, Is.EqualTo(sourceRoute.SplineSegments[^1].End),
            "The opposite portal endpoint remains fixed after insertion.");
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(1));
        Assert.That(window.SplineAnchorDetailsText.Text, Does.Contain("Point 2 of 4")
            .And.Contain("intermediate anchor").And.Contain("Incoming tangent handle")
            .And.Contain("Outgoing tangent handle"));
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.True);
        Assert.That(window.Canvas.SelectedSplineAnchorOutgoingSpanIndex, Is.EqualTo(1),
            "The selected anchor's outgoing segment is the insertion target.");

        var afterIntermediateInsertBytes = codec.WriteForEditor(viewModel.Document!);
        await ClickAsync(window, window.AddSplinePointButton);
        var afterIntermediateInsert = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        Assert.That(afterIntermediateInsert.SplineSegments, Has.Count.EqualTo(sourceRoute.SplineSegments.Count + 2),
            "Add point after the selected intermediate anchor inserts between it and its next neighbor. "
                + viewModel.StatusText + " " + viewModel.TechnicalDetailsText);
        Assert.That(afterIntermediateInsert.SplineSegments[0], Is.EqualTo(afterEndpointInsert.SplineSegments[0]),
            "The span upstream of the selected outgoing segment is preserved exactly.");
        Assert.That(afterIntermediateInsert.SplineSegments.Skip(3),
            Is.EqualTo(afterEndpointInsert.SplineSegments.Skip(2)),
            "The route section downstream of the selected outgoing segment is preserved exactly.");
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(2));
        Assert.That(window.SplineAnchorDetailsText.Text, Does.Contain("Point 3 of 5"));
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.Not.EqualTo(afterIntermediateInsertBytes));

        var insertedBytes = codec.WriteForEditor(viewModel.Document!);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route.SplineSegments,
            Has.Count.EqualTo(sourceRoute.SplineSegments.Count + 1), "Undo reverses the second button insertion.");
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(insertedBytes),
            "Redo restores the selected-anchor insertion exactly.");

        var addedAnchor = viewModel.Scene!.SplineAnchorPoints.Single(item =>
            item.ConnectionId == connectionId && item.AnchorIndex == 2);
        var originalCenterline = viewModel.Scene.SplineCenterlines.Single(item =>
            item.ConnectionId == connectionId).Points.ToArray();
        var originalRoute = viewModel.Document.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        var moveDeltas = new[] { (20, 0), (0, 20), (-20, 0), (0, -20), (40, 0), (0, 40), (-40, 0), (0, -40) };
        var validDelta = moveDeltas.FirstOrDefault(delta => EditorCommandPreview.ApplyForAuthoring(viewModel.Document!,
            new MoveSplineAnchorCommand(connectionId, 2, delta.Item1, delta.Item2)).Success);
        Assert.That(validDelta, Is.Not.EqualTo(default((int, int))),
            "The inserted anchor can move by a nearby physically valid amount.");
        var movedAnchor = new PointHalfCm(addedAnchor.Position.X2 + validDelta.Item1,
            addedAnchor.Position.Y2 + validDelta.Item2);
        window.Canvas.ZoomAt(window.Canvas.WorldToCanvasPoint(addedAnchor.Position), 100);
        var dragStart = CanvasPoint(window, viewModel.Scene!, addedAnchor.Position);
        var dragEnd = CanvasPoint(window, viewModel.Scene!, movedAnchor);
        await ClickAsync(window, window.ToolButtons[EditorMapTool.EditSpline]);
        Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.EditSpline));
        window.MouseDown(dragStart, MouseButton.Left, RawInputModifiers.None);
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(2));
        Assert.That(window.Canvas.ActiveGestureKind, Is.EqualTo("MoveSplineAnchor"));
        window.MouseMove(dragEnd, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.ActiveGeometryPreview?.Command, Is.TypeOf<MoveSplineAnchorCommand>());
        var anchorPreview = window.Canvas.ActiveGeometryPreview!;
        var previewRoute = anchorPreview.Candidate.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        Assert.That(previewRoute.SplineSegments[1].End, Is.Not.EqualTo(originalRoute.SplineSegments[1].End));
        Assert.That(previewRoute.SplineSegments[2].Start, Is.Not.EqualTo(originalRoute.SplineSegments[2].Start),
            "Moving an intermediate point updates both adjacent spline spans immediately.");
        var previewCenterline = anchorPreview.Scene.SplineCenterlines.Single(item =>
            item.ConnectionId == connectionId).Points.ToArray();
        Assert.That(previewCenterline, Is.Not.EqualTo(originalCenterline),
            "The full spline centerline follows the moved anchor before release.");
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(insertedBytes),
            "Anchor movement previews before the release transaction.");
        window.MouseUp(dragEnd, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        var movedBytes = codec.WriteForEditor(viewModel.Document!);
        Assert.That(movedBytes, Is.Not.EqualTo(insertedBytes));
        Assert.That(viewModel.Scene!.SplineCenterlines.Single(item => item.ConnectionId == connectionId).Points,
            Is.EqualTo(previewCenterline), "The committed anchor edit matches the complete pre-release preview.");
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(insertedBytes));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(movedBytes));
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(insertedBytes));

        await ClickAsync(window, window.RemoveSplinePointButton);
        var removedBytes = codec.WriteForEditor(viewModel.Document!);
        var afterRemove = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route.SplineSegments;
        Assert.That(afterRemove, Has.Count.EqualTo(sourceRoute.SplineSegments.Count + 1));
        Assert.That(afterRemove[0], Is.EqualTo(afterEndpointInsert.SplineSegments[0]),
            "Removing the later point preserves the earlier endpoint split exactly.");
        Assert.That(afterRemove[^1].End, Is.EqualTo(sourceRoute.SplineSegments[^1].End),
            "Removing an intermediate point preserves both portal endpoints.");
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(insertedBytes),
            "Undo restores the removed point and its exact tangent split.");
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(removedBytes));

        window.Canvas.FitToBounds();
        var finalAnchors = viewModel.Scene!.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId)
            .OrderBy(item => item.AnchorIndex).ToArray();
        var lastEndpointPoint = CanvasPoint(window, viewModel.Scene!, finalAnchors[^1].Position);
        window.MouseDown(lastEndpointPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(lastEndpointPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(finalAnchors.Length - 1));
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.False,
            "Add point after is disabled when the last endpoint has no outgoing segment.");
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False);

        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        Assert.That(viewModel.StatusText, Does.StartWith("Saved "),
            "The spline document should be written before checking its Save/Reopen round trip.");
        var savedBytes = await File.ReadAllBytesAsync(path);
        Assert.That(savedBytes, Is.EqualTo(removedBytes),
            "Save writes the exact canonical multi-span route that the editor displayed.");
        var reopenedViewModel = TestSupport.CreateViewModel();
        await reopenedViewModel.OpenPathAsync(path);
        Assert.That(codec.WriteForEditor(reopenedViewModel.Document!), Is.EqualTo(savedBytes),
            "The button-edited multi-span spline survives Save/Reopen with canonical bytes intact.");
        Assert.That(DungeonValidator.Validate(reopenedViewModel.Document!), Is.Empty);

        while (viewModel.Scene!.SplineAnchorPoints.Count(item => item.ConnectionId == connectionId) > 2)
        {
            await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[1]!);
            Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.True,
                "Every remaining interior anchor stays removable regardless of its position in the ordered spline.");
            var beforeRemoval = codec.WriteForEditor(viewModel.Document!);
            var endpointsBeforeRemoval = viewModel.Scene.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId)
                .OrderBy(item => item.AnchorIndex).Select(item => item.Position).ToArray();
            await ClickAsync(window, window.RemoveSplinePointButton);
            var afterRemoval = codec.WriteForEditor(viewModel.Document!);
            var endpointsAfterRemoval = viewModel.Scene!.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId)
                .OrderBy(item => item.AnchorIndex).Select(item => item.Position).ToArray();
            Assert.That(endpointsAfterRemoval[0], Is.EqualTo(endpointsBeforeRemoval[0]));
            Assert.That(endpointsAfterRemoval[^1], Is.EqualTo(endpointsBeforeRemoval[^1]));
            Assert.That(endpointsAfterRemoval, Has.Length.EqualTo(endpointsBeforeRemoval.Length - 1));
            await TestSupport.ExecuteAsync(viewModel.UndoCommand);
            Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(beforeRemoval));
            await TestSupport.ExecuteAsync(viewModel.RedoCommand);
            Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(afterRemoval));
        }
        Assert.That(viewModel.Scene!.SplineAnchorPoints.Count(item => item.ConnectionId == connectionId), Is.EqualTo(2),
            "Repeated removal reaches the two protected portal endpoints and no fewer anchors.");

        window.Canvas.FitToBounds();
        var tangentHandle = viewModel.Scene!.SplineControlHandles.First(item => item.ConnectionId == connectionId);
        var tangentPoint = CanvasPoint(window, viewModel.Scene, tangentHandle.Position);
        window.MouseDown(tangentPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(tangentPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(tangentHandle.ControlPointIndex == 1
                ? tangentHandle.SpanIndex : tangentHandle.SpanIndex + 1),
            "Selecting a tangent handle selects its neighboring anchor for Inspector editing.");

        await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[0]!);
        await ClickAsync(window, window.AddSplinePointButton);
        await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[1]!);
        var passageRouteBeforeDeleteKey = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        window.Canvas.Focus();
        window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, "Delete");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.StatusText, Does.StartWith("Passage "),
            "Bare Delete remains routed to passage deletion, independently of the visible Remove point action.");
        if (viewModel.Document!.Connections.Any(item => item.Id == connectionId))
            Assert.That(viewModel.Document.Corridors.Single(item => item.ConnectionId == connectionId).Route,
                Is.EqualTo(passageRouteBeforeDeleteKey),
                "A rejected passage deletion does not remove the selected spline anchor.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task SplineNumericInspectorPersistsInvalidDraftAndPromotesAfterRepair()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineDocument();
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "spline-authoring-draft.dungeon.json");
        var originalBytes = codec.WriteCanonical(document);
        await File.WriteAllBytesAsync(path, originalBytes);

        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        viewModel.SelectedPassageId = connectionId;
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[1]!);
        Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.Select),
            "Numeric edits are available without activating Edit Spline.");
        Assert.That(window.SplineAnchorXBox.IsEnabled, Is.True);

        var originalAnchor = viewModel.Scene!.SplineAnchorPoints.Single(item =>
            item.ConnectionId == connectionId && item.AnchorIndex == 1).Position;
        var originalCenterline = viewModel.Scene.SplineCenterlines.Single(item => item.ConnectionId == connectionId)
            .Points.ToArray();
        PointHalfCm? invalidTarget = null;
        MapScene? invalidPreviewScene = null;
        foreach (var target in new[]
        {
            new PointHalfCm(500_000, originalAnchor.Y2), new PointHalfCm(-500_000, originalAnchor.Y2),
            new PointHalfCm(250_000, originalAnchor.Y2), new PointHalfCm(-250_000, originalAnchor.Y2),
            new PointHalfCm(originalAnchor.X2, 500_000), new PointHalfCm(originalAnchor.X2, -500_000),
            new PointHalfCm(originalAnchor.X2, 250_000), new PointHalfCm(originalAnchor.X2, -250_000)
        })
        {
            var candidate = EditorCommandPreview.ApplyForAuthoring(document,
                new MoveSplineAnchorCommand(connectionId, 1,
                    target.X2 - originalAnchor.X2, target.Y2 - originalAnchor.Y2));
            if (candidate.Success && candidate.Value != null && DungeonValidator.Validate(candidate.Value).Count > 0)
            {
                var candidateScene = DungeonSceneBuilder.Build(candidate.Value);
                var centerline = candidateScene.SplineCenterlines.Single(item => item.ConnectionId == connectionId);
                if (centerline.HasReliableFootprint) continue;
                invalidTarget = target;
                invalidPreviewScene = candidateScene;
                break;
            }
        }
        Assert.That(invalidTarget, Is.Not.Null,
            "The fixture exposes a structurally valid anchor edit whose current route has no materializable footprint.");
        Assert.That(invalidPreviewScene!.SplineCenterlines.Single(item => item.ConnectionId == connectionId).Points,
            Is.Not.Empty, "A route that cannot produce a footprint still has a visible authored centerline.");
        Assert.That(invalidPreviewScene.Fills.Any(fill => fill.IsCorridor && fill.ConnectionId == connectionId), Is.False,
            "The preview must not draw the old corridor footprint as if it matched the edited spline.");

        var invalidCoordinate = invalidTarget!.Value.X2 != originalAnchor.X2
            ? invalidTarget.Value.X2 : invalidTarget.Value.Y2;
        var coordinateBox = invalidTarget.Value.X2 != originalAnchor.X2
            ? window.SplineAnchorXBox : window.SplineAnchorYBox;
        coordinateBox.Focus();
        coordinateBox.Text = decimal.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes),
            "An out-of-range decimal is rejected before half-centimeter conversion and leaves the project unchanged.");
        Assert.That(viewModel.StatusText, Does.Contain("supported coordinate"));

        coordinateBox.Focus();
        coordinateBox.Text = (invalidCoordinate / 2d)
            .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();

        Assert.That(viewModel.Document!.SchemaVersion, Is.EqualTo(5));
        Assert.That(viewModel.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var authoredAnchor = viewModel.Scene!.SplineAnchorPoints.Single(item => item.ConnectionId == connectionId
            && item.AnchorIndex == 1).Position;
        Assert.That(authoredAnchor, Is.EqualTo(invalidTarget.Value));
        Assert.That(viewModel.AuthoringGeometryStatus, Is.EqualTo("Draft — validate when ready."));
        Assert.That(viewModel.AuthoringGeometryDetails, Is.Empty,
            "Physical diagnostics stay out of the ordinary editing experience.");
        var currentSplineLine = viewModel.Scene.SplineCenterlines.Single(item => item.ConnectionId == connectionId);
        Assert.That(currentSplineLine.Points, Is.Not.Empty,
            "An invalid physical Draft still presents its authored centerline.");
        Assert.That(currentSplineLine.Points, Is.Not.EqualTo(originalCenterline),
            "Numeric anchor editing uses the same updated centerline scene as canvas editing.");
        Assert.That(currentSplineLine.HasReliableFootprint, Is.False);
        Assert.That(viewModel.Scene.Fills.Any(fill => fill.IsCorridor && fill.ConnectionId == connectionId), Is.False,
            "An unavailable footprint must not fall back to the old cached corridor polygon.");
        Assert.That(viewModel.StatusIsError, Is.False,
            "A physically invalid but structurally safe authored edit is nonblocking.");
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.Select));
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.True);
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.True);
        Assert.That(window.ValidateGeometryButton.IsVisible, Is.True);

        await ClickAsync(window, window.ValidateGeometryButton);
        Assert.That(viewModel.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft),
            "Explicit validation rejects promotion without discarding the editable Draft.");
        Assert.That(viewModel.AuthoringGeometryStatus, Does.StartWith("Validation failed"));
        Assert.That(viewModel.AuthoringGeometryDetails, Is.Not.Empty,
            "Physical diagnostics are available after an explicit validation request.");

        var invalidBytes = codec.WriteForEditor(viewModel.Document);
        var invalidAnchorCount = viewModel.Scene.SplineAnchorPoints.Count(item => item.ConnectionId == connectionId);
        await ClickAsync(window, window.RemoveSplinePointButton);
        Assert.That(viewModel.Scene!.SplineAnchorPoints.Count(item => item.ConnectionId == connectionId),
            Is.EqualTo(invalidAnchorCount - 1),
            "An intermediate anchor can be removed while the authored physical geometry is invalid.");
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(invalidBytes),
            "Undo restores the exact invalid authoring draft after a permissive removal.");
        await ClickAsync(window, (Button)window.SplineAnchorListPanel.Children[1]!);

        Assert.That(codec.ReadForAuthoring(invalidBytes).Success, Is.True);
        Assert.That(codec.ReadAndValidate(invalidBytes).Success, Is.False,
            "Strict geometry loading rejects the physically invalid authoring draft.");
        Assert.That(DungeonValidator.ValidateForSimulation(viewModel.Document).Count, Is.GreaterThan(0));

        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        Assert.That(viewModel.StatusText, Does.StartWith("Saved "));
        var savedDraftBytes = await File.ReadAllBytesAsync(path);
        Assert.That(savedDraftBytes, Is.EqualTo(invalidBytes));
        var reopenedViewModel = TestSupport.CreateViewModel();
        await reopenedViewModel.OpenPathAsync(path);
        Assert.That(codec.WriteForEditor(reopenedViewModel.Document!), Is.EqualTo(savedDraftBytes));
        Assert.That(reopenedViewModel.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));

        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(originalBytes),
            "Undo restores the source schema and exact canonical state.");
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(invalidBytes),
            "Redo restores the exact physically invalid draft.");
        Assert.That(viewModel.AuthoringGeometryStatus, Is.EqualTo("Draft — validate when ready."));

        coordinateBox.Focus();
        coordinateBox.Text = ((invalidTarget.Value.X2 != originalAnchor.X2
                ? originalAnchor.X2 : originalAnchor.Y2) / 2d)
            .ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.AuthoringGeometryStatus, Is.EqualTo("Draft — validate when ready."));
        await ClickAsync(window, window.ValidateGeometryButton);
        Assert.That(viewModel.Document!.SchemaVersion, Is.EqualTo(5));
        Assert.That(viewModel.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Validated));
        Assert.That(DungeonValidator.ValidateForSimulation(viewModel.Document), Is.Empty);
        Assert.DoesNotThrow(() => codec.WriteCanonical(viewModel.Document));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task UnmaterializedSplineRemainsVisibleAndSelectableAfterReopenDeselectionAndToolSwitch()
    {
        using var temp = new TempDirectory();
        var (source, connectionId) = TestSupport.CreateSplineDocument();
        var connection = source.Connections.Single(item => item.Id == connectionId);
        var sourceRoute = source.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        DungeonDocument? invalidDraft = null;
        var offsets = new[] { -120_000, -60_000, -30_000, 30_000, 60_000, 120_000 };
        for (var spanIndex = 0; spanIndex < sourceRoute.SplineSegments.Count && invalidDraft == null; spanIndex++)
        for (var controlPointIndex = 1; controlPointIndex <= 2 && invalidDraft == null; controlPointIndex++)
        foreach (var deltaX2 in offsets)
        foreach (var deltaY2 in offsets)
        {
            var applied = EditorCommandPreview.ApplyForAuthoring(source,
                new MoveSplineControlPointCommand(connectionId, spanIndex, controlPointIndex,
                    deltaX2, deltaY2, breakTangent: true));
            if (!applied.Success || applied.Value == null) continue;
            var route = applied.Value.Corridors.Single(item => item.ConnectionId == connectionId).Route;
            if (SplineRouteGeometry.TryMaterialize(applied.Value, connection, route.SplineSegments, out _, out _)) continue;
            invalidDraft = applied.Value;
            break;
        }

        Assert.That(invalidDraft, Is.Not.Null,
            "The fixture must produce a structurally valid spline with no physical polygon.");
        Assert.That(invalidDraft!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "unmaterialized-spline.dungeon.json");
        var draftBytes = codec.WriteAuthoringDocument(invalidDraft);
        await File.WriteAllBytesAsync(path, draftBytes);

        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.EqualTo(draftBytes));
        var scene = viewModel.Scene!;
        var centerline = scene.SplineCenterlines.Single(item => item.ConnectionId == connectionId);
        Assert.That(centerline.HasReliableFootprint, Is.False);
        Assert.That(scene.Fills.Any(fill => fill.IsCorridor && fill.ConnectionId == connectionId), Is.False);
        Assert.That(centerline.VisualWidthCm, Is.EqualTo(DocumentLimits.MinimumPassageWidthCm));

        var clickPointHalf = centerline.Points.Skip(2).Take(Math.Max(1, centerline.Points.Count - 4))
            .First(point => SceneHitTest.PassageCandidatesAt(scene, point.X2 / 2d, point.Y2 / 2d)
                .FirstOrDefault() == connectionId);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var centerCm = new PointCm((int)Math.Round(clickPointHalf.X2 / 2d),
            (int)Math.Round(clickPointHalf.Y2 / 2d));
        var crossingRoom = new PolygonPaint("render-test-room", new[]
        {
            new PointCm(centerCm.X - 150, centerCm.Y - 150), new PointCm(centerCm.X + 150, centerCm.Y - 150),
            new PointCm(centerCm.X + 150, centerCm.Y + 150), new PointCm(centerCm.X - 150, centerCm.Y + 150)
        }, "#ffffff", false);
        var crossingScene = new MapScene(scene.Background, scene.GridColor, scene.Fills.Append(crossingRoom),
            scene.Walls, scene.Doors, scene.Labels, scene.MinX, scene.MinY, scene.MaxX, scene.MaxY,
            scene.GridSpacingCm, scene.CorridorPathHandles, scene.SplineControlHandles,
            scene.SplineAnchorPoints, scene.SplineCenterlines);
        window.Canvas.SetScene(crossingScene, null, null, fit: false);
        window.Canvas.FitToBounds();
        window.Canvas.ZoomAt(window.Canvas.WorldToCanvasPoint(clickPointHalf), 100);
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.Canvas.SceneForInspector!.SplineCenterlines.Single(item => item.ConnectionId == connectionId)
            .VisualWidthCm, Is.EqualTo(DocumentLimits.MinimumPassageWidthCm),
            "The normal document scene exposes a persistent width-aware spline path.");
        var screenPoint = CanvasPoint(window, scene, clickPointHalf);
        window.MouseDown(screenPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(screenPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(connectionId),
            "The visible fallback path selects its owning passage without a physical polygon.");

        viewModel.SelectedPassageId = null;
        viewModel.MapTool = EditorMapTool.CreateRoom;
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedPassageId, Is.Null);
        var persistentPath = window.Canvas.SceneForInspector!.SplineCenterlines
            .Single(item => item.ConnectionId == connectionId);
        Assert.That(persistentPath.HasReliableFootprint, Is.False);
        Assert.That(persistentPath.Points, Is.EqualTo(centerline.Points),
            "Deselecting and switching tools removes edit affordances but retains the complete authored path.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task AddPointTurnsANewTwoAnchorSplineIntoAnEditableMultiSpanCurve()
    {
        using var temp = new TempDirectory();
        var (document, connectionId) = TestSupport.CreateSplineConvertibleDocument();
        var codec = new ProjectJsonCodec();
        var path = Path.Combine(temp.Path, "two-anchor-spline.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(document));
        var viewModel = TestSupport.CreateViewModel();
        await viewModel.OpenPathAsync(path);
        viewModel.SelectedPassageId = connectionId;
        viewModel.SetSelectedPassageGeometryMode("Spline");
        Assert.That(viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId)
            .Route.SplineSegments, Has.Count.EqualTo(1), "A new spline begins with two portal anchors and one span.");
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        window.Canvas.FitToBounds();
        await ClickAsync(window, window.ToolButtons[EditorMapTool.EditSpline]);

        Assert.That(window.SplinePointEditingPanel.IsVisible, Is.True);
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.False,
            "Point insertion is disabled until a specific anchor is selected.");
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False);
        var sourceBytes = codec.WriteCanonical(viewModel.Document!);

        var span = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId)
            .Route.SplineSegments.Single();
        var midpoint = new PointHalfCm(
            (int)Math.Round((span.Start.X2 + 3d * span.Control1.X2 + 3d * span.Control2.X2 + span.End.X2) / 8d,
                MidpointRounding.AwayFromZero),
            (int)Math.Round((span.Start.Y2 + 3d * span.Control1.Y2 + 3d * span.Control2.Y2 + span.End.Y2) / 8d,
                MidpointRounding.AwayFromZero));
        window.Canvas.ZoomAt(window.Canvas.WorldToCanvasPoint(midpoint), 100);
        var pointOnCurve = CanvasPoint(window, viewModel.Scene!, midpoint);
        Assert.That(SceneHitTest.PassageCandidatesAt(viewModel.Scene!, midpoint.X2 / 2, midpoint.Y2 / 2,
            9 / window.Canvas.ZoomScale), Does.Contain(connectionId));
        window.MouseDown(pointOnCurve, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(pointOnCurve, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.Null);
        Assert.That(viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId)
            .Route.SplineSegments, Has.Count.EqualTo(1),
            "Clicking the curve body does not insert a point or arm an ambiguous insertion mode.");

        window.Canvas.FitToBounds();
        Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.EditSpline));
        var firstAnchor = viewModel.Scene!.SplineAnchorPoints.Single(item => item.AnchorIndex == 0);
        var anchorPoint = CanvasPoint(window, viewModel.Scene, firstAnchor.Position);
        window.MouseDown(anchorPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(anchorPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(0));
        Assert.That(window.AddSplinePointButton.IsEnabled, Is.True);
        Assert.That(window.RemoveSplinePointButton.IsEnabled, Is.False);
        Assert.That(window.Canvas.SelectedSplineAnchorOutgoingSpanIndex, Is.EqualTo(0));
        await ClickAsync(window, window.AddSplinePointButton);

        var route = viewModel.Document!.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        Assert.That(route.SplineSegments, Has.Count.EqualTo(2));
        Assert.That(viewModel.Scene!.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId).ToArray(), Has.Length.EqualTo(3));
        Assert.That(window.Canvas.SelectedSplineAnchorIndex, Is.EqualTo(1));
        Assert.That(window.SplineAnchorDetailsText.Text, Does.Contain("Point 2 of 3").And.Contain("intermediate anchor"));
        var insertedAnchor = viewModel.Scene.SplineAnchorPoints.Single(item =>
            item.ConnectionId == connectionId && item.AnchorIndex == 1);
        var deltas = new[] { (20, 0), (0, 20), (-20, 0), (0, -20), (40, 0), (0, 40), (-40, 0), (0, -40) };
        var validDelta = deltas.FirstOrDefault(delta => EditorCommandPreview.Apply(viewModel.Document!,
            new MoveSplineAnchorCommand(connectionId, 1, delta.Item1, delta.Item2)).Success);
        Assert.That(validDelta, Is.Not.EqualTo(default((int, int))));
        var movedAnchor = new PointHalfCm(insertedAnchor.Position.X2 + validDelta.Item1,
            insertedAnchor.Position.Y2 + validDelta.Item2);
        var insertedAnchorScreen = CanvasPoint(window, viewModel.Scene, insertedAnchor.Position);
        var movedAnchorScreen = CanvasPoint(window, viewModel.Scene, movedAnchor);
        window.MouseDown(insertedAnchorScreen, MouseButton.Left, RawInputModifiers.None);
        Assert.That(window.Canvas.ActiveGestureKind, Is.EqualTo("MoveSplineAnchor"),
            "The new anchor selected by Add point after can immediately be grabbed and edited.");
        window.MouseMove(movedAnchorScreen, RawInputModifiers.LeftMouseButton);
        window.MouseUp(movedAnchorScreen, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(codec.WriteForEditor(viewModel.Document!), Is.Not.EqualTo(sourceBytes));
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task UnifiedInspectorNavigatesAndDeletesTheExactConnectedPassage()
    {
        using var temp = new TempDirectory();
        var codec = new ProjectJsonCodec();
        var blank = new StudioProjectService(codec).CreateBlank();
        var floorId = blank.Floors.Single().Id;
        static PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
        {
            new PointCm(x, y), new PointCm(x + width, y), new PointCm(x + width, y + height), new PointCm(x, y + height)
        });
        var rooms = new[]
        {
            new RoomModel("inspector-room-a", floorId, Rectangle(0, 0, 1_000, 4_000), RoomRole.Entrance,
                null, "studio.room/manual", new RoomContent("North Hall", Array.Empty<string>()), null),
            new RoomModel("inspector-room-b", floorId, Rectangle(2_500, 0, 1_000, 4_000), RoomRole.Exit,
                null, "studio.room/manual", new RoomContent("South Hall", Array.Empty<string>()), null)
        };
        var draft = blank.WithEditingState(rooms, rooms[0].Id, rooms[1].Id,
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(),
            2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var session = new EditorSession(codec);
        Assert.That(session.Replace(session.Snapshot.Revision, draft, asSaved: true).Success, Is.True);
        var firstConnection = new CreateConnectionCommand(rooms[0].Id, rooms[1].Id,
            "inspector-passage-a", "inspector-corridor-a", "inspector-door-a1", "inspector-door-a2");
        var connected = session.Apply(session.Snapshot.Revision, firstConnection);
        Assert.That(connected.Success, Is.True, string.Join(Environment.NewLine, connected.Diagnostics));
        var path = Path.Combine(temp.Path, "unified-inspector.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(connected.Value!.Document!));

        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await viewModel.OpenPathAsync(path);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.EmptyInspectorState.IsVisible, Is.True);
        Assert.That(window.RoomInspectorSection.IsVisible, Is.False);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.False);
        viewModel.SelectRoom(rooms[0].Id);
        Assert.That(window.RoomInspectorSection.IsVisible, Is.True);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.False);
        Assert.That(window.InspectorHeader.Children.OfType<Border>().Select(group => group.Name), Is.EqualTo(new[]
        {
            "ProjectStatusGroup", "RoomIdentityGroup", "ConnectionIdentityGroup"
        }));
        Assert.That(window.RoomIdentityGroup.IsVisible, Is.True);
        Assert.That(window.ConnectionIdentityGroup.IsVisible, Is.False);
        Assert.That(window.RoomInspectorSection.Children.OfType<Border>().Select(group => group.Name), Is.EqualTo(new[]
        {
            "RoomGeometryGroup", "RoomConnectionsGroup", "RoomPropertiesGroup", "RoomAuthoredContentGroup", "RoomActionsGroup"
        }));
        Assert.That(window.RoomInspectorText.Text, Does.Contain("North Hall").And.Contain("Axis-aligned rectangle"));
        Assert.That(window.RoomInspectorText.Text, Does.Not.Contain(rooms[0].Id));
        Assert.That(window.RoomIdentityText.Text, Is.EqualTo("Room ID · " + rooms[0].Id));
        window.RoomIdentityText.SelectAll();
        Assert.That(window.RoomIdentityText.SelectedText, Is.EqualTo(window.RoomIdentityText.Text));
        Assert.That(window.RoomIdentityText.CanCopy, Is.True);
        window.RoomIdentityText.ClearSelection();
        Assert.That(viewModel.RoomConnectionOptions.Select(option => option.Id), Is.EqualTo(new[] { firstConnection.ConnectionId }));

        var firstPassageButton = window.RoomConnectionsPanel.Children.OfType<Button>()
            .Single(button => Equals(button.Tag, firstConnection.ConnectionId));
        Assert.That(firstPassageButton.Content!.ToString(), Is.EqualTo("Passage 01 → South Hall"));
        var sourceBytesBeforeSelection = codec.WriteCanonical(viewModel.Document!);
        await ClickAsync(window, firstPassageButton);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(firstConnection.ConnectionId));
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(sourceBytesBeforeSelection),
            "Selecting a readable passage label routes to its exact connection without changing the document.");
        await ClickAsync(window, window.AddParallelPassageButton);
        var parallelId = viewModel.Document!.Connections.Single(connection => connection.Id != firstConnection.ConnectionId).Id;

        viewModel.SelectRoom(rooms[0].Id);
        Assert.That(window.RoomConnectionsPanel.Children.OfType<Button>().Select(button => (string)button.Tag!),
            Is.EquivalentTo(new[] { firstConnection.ConnectionId, parallelId }),
            "Each incident connection, including the parallel passage, is listed by its stable identity.");
        var parallelLabels = window.RoomConnectionsPanel.Children.OfType<Button>().Select(button => button.Content!.ToString()!).ToArray();
        Assert.That(parallelLabels, Is.EquivalentTo(new[] { "Passage 01 → South Hall", "Passage 02 → South Hall" }),
            "Parallel passages remain distinct through canonical ConnectionId ordering.");
        Assert.That(parallelLabels.All(label => !label.Contains(firstConnection.ConnectionId, StringComparison.Ordinal)
            && !label.Contains(parallelId, StringComparison.Ordinal)), Is.True);
        var canonicalOrdinals = viewModel.Document.Connections.OrderBy(connection => connection.Id, StringComparer.Ordinal)
            .Select((connection, index) => (connection.Id, Ordinal: index + 1))
            .ToDictionary(item => item.Id, item => item.Ordinal, StringComparer.Ordinal);
        foreach (var directoryPassageButton in window.RoomConnectionsPanel.Children.OfType<Button>())
        {
            var connectionId = (string)directoryPassageButton.Tag!;
            Assert.That(directoryPassageButton.Content!.ToString(),
                Is.EqualTo($"Passage {canonicalOrdinals[connectionId]:D2} → South Hall"),
                "Each readable passage ordinal is bound to its canonical ConnectionId.");
        }

        var passageButton = window.RoomConnectionsPanel.Children.OfType<Button>()
            .Single(button => Equals(button.Tag, parallelId));
        await ClickAsync(window, passageButton);
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(parallelId));
        Assert.That(viewModel.SelectedRoomId, Is.Null);
        Assert.That(window.RoomInspectorSection.IsVisible, Is.False);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.True);
        Assert.That(window.RoomIdentityGroup.IsVisible, Is.False);
        Assert.That(window.ConnectionIdentityGroup.IsVisible, Is.True);
        Assert.That(window.PassageInspectorSection.Children.OfType<Border>().Select(group => group.Name), Is.EqualTo(new[]
        {
            "PassageEndpointsGroup", "CorridorGeometryGroup", "PassageValidationGroup", "PassageActionsGroup"
        }));
        var parallelCorridorId = viewModel.Document.Corridors.Single(corridor => corridor.ConnectionId == parallelId).Id;
        var parallelOrdinal = canonicalOrdinals[parallelId];
        Assert.That(window.PassageInspectorText.Text,
            Does.Contain($"Passage {parallelOrdinal:D2}").And.Contain("From: North Hall").And.Contain("To: South Hall")
                .And.Contain("Route: ").And.Contain("Minimum width: 200 cm"));
        Assert.That(window.PassageInspectorText.Text, Does.Not.Contain(parallelId));
        Assert.That(window.PassageInspectorText.Text, Does.Not.Contain(parallelCorridorId));
        Assert.That(window.ConnectionIdentityText.Text, Is.EqualTo("Connection ID · " + parallelId));
        window.ConnectionIdentityText.SelectAll();
        Assert.That(window.ConnectionIdentityText.SelectedText, Is.EqualTo(window.ConnectionIdentityText.Text));
        Assert.That(window.ConnectionIdentityText.CanCopy, Is.True);
        window.ConnectionIdentityText.ClearSelection();
        Assert.That(window.CorridorIdentityText.Text, Is.EqualTo("Corridor ID · " + parallelCorridorId));
        Assert.That(window.PassageRoomADoorLabel.Text, Is.EqualTo("From room door · North Hall"));
        Assert.That(window.PassageRoomBDoorLabel.Text, Is.EqualTo("To room door · South Hall"));
        var passageDoors = viewModel.Document.Doors.Where(door => door.CorridorId == parallelCorridorId).ToArray();
        Assert.That(window.EndpointADoorIdentityText.Text,
            Is.EqualTo($"Door ID · {passageDoors.Single(door => door.RoomId == rooms[0].Id).Id}\nDefinition · {passageDoors.Single(door => door.RoomId == rooms[0].Id).DoorDefinitionId}"));
        Assert.That(window.EndpointBDoorIdentityText.Text,
            Is.EqualTo($"Door ID · {passageDoors.Single(door => door.RoomId == rooms[1].Id).Id}\nDefinition · {passageDoors.Single(door => door.RoomId == rooms[1].Id).DoorDefinitionId}"));

        if (viewModel.CanEditSelectedSplineRoute)
        {
            await ClickAsync(window, window.ToolButtons[EditorMapTool.EditSpline]);
            Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.EditSpline));
            Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.EditSpline));
        }
        else
        {
            await ClickAsync(window, window.EditPassagePathButton);
            Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.EditCorridor));
            Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.EditCorridor));
        }
        await ClickAsync(window, window.EditPassagePortalButton);
        Assert.That(viewModel.MapTool, Is.EqualTo(EditorMapTool.EditVertices));
        Assert.That(window.ToolButtons.Values.Count(button => button.IsChecked == true), Is.EqualTo(1));
        Assert.That(viewModel.SelectedPassageId, Is.EqualTo(parallelId));

        await ClickAsync(window, window.DeletePassageButton);
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id), Is.EqualTo(new[] { firstConnection.ConnectionId }));
        Assert.That(viewModel.SelectedPassageId, Is.Null);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.False);
        Assert.That(window.EmptyInspectorState.IsVisible, Is.True);
        Assert.That(viewModel.StatusText, Does.Contain(parallelId).And.Contain("deleted"));
        viewModel.Undo();
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id),
            Is.EquivalentTo(new[] { firstConnection.ConnectionId, parallelId }));
        Assert.That(viewModel.SelectedPassageId, Is.Null, "Undo refreshes the Inspector without restoring a stale selection.");
        viewModel.Redo();
        Assert.That(viewModel.Document!.Connections.Select(connection => connection.Id), Is.EqualTo(new[] { firstConnection.ConnectionId }));

        var reopened = TestSupport.CreateViewModel();
        await reopened.OpenPathAsync(path);
        Assert.That(reopened.SelectedRoomId, Is.Null);
        Assert.That(reopened.SelectedPassageId, Is.Null);
        Assert.That(reopened.Document!.Connections.Select(connection => connection.Id), Is.EqualTo(new[] { firstConnection.ConnectionId }));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task ContextualInspectorGroupsRemainReachableByScrollingAtMinimumWindowHeight()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel)
        {
            Width = 1_100,
            Height = 620
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        await ClickAsync(window, window.NewGeneratedButton);
        viewModel.SelectedPassageId = viewModel.Document!.Connections[0].Id;
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.InspectorPanel.Width, Is.EqualTo(312));
        Assert.That(window.InspectorScrollViewer.VerticalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Auto));
        Assert.That(window.InspectorScrollViewer.HorizontalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Disabled));
        Assert.That(window.InspectorScrollViewer.Extent.Height, Is.GreaterThan(window.InspectorScrollViewer.Viewport.Height),
            "The contextual Inspector remains vertically scrollable in a smaller supported window.");
        var projectStatusBounds = BoundsInHost(window, window.ProjectStatusGroup);
        var selectedIdentityBounds = BoundsInHost(window, window.ConnectionIdentityGroup);
        Assert.That(window.ProjectStatusGroup.IsEffectivelyVisible, Is.True);
        Assert.That(window.ConnectionIdentityGroup.IsEffectivelyVisible, Is.True);

        window.InspectorScrollViewer.Offset = new Vector(0, window.InspectorScrollViewer.Extent.Height);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.InspectorScrollViewer.Offset.Y,
            Is.EqualTo(Math.Max(0, window.InspectorScrollViewer.Extent.Height - window.InspectorScrollViewer.Viewport.Height)).Within(1));
        var mapToolsOrigin = window.MapToolsGroup.TranslatePoint(new Point(0, 0), window.InspectorScrollViewer);
        Assert.That(mapToolsOrigin, Is.Not.Null);
        Assert.That(mapToolsOrigin!.Value.Y + window.MapToolsGroup.Bounds.Height,
            Is.LessThanOrEqualTo(window.InspectorScrollViewer.Viewport.Height + 1));
        Assert.That(BoundsInHost(window, window.ProjectStatusGroup), Is.EqualTo(projectStatusBounds),
            "Project status stays visible while the editing body scrolls.");
        Assert.That(BoundsInHost(window, window.ConnectionIdentityGroup), Is.EqualTo(selectedIdentityBounds),
            "The selected connection and its stable identity stay visible while the editing body scrolls.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task UnifiedInspectorEditsRectanglesAtomicallyAndDescribesPolygonRooms()
    {
        using var temp = new TempDirectory();
        var codec = new ProjectJsonCodec();
        var blank = new StudioProjectService(codec).CreateBlank();
        var floorId = blank.Floors.Single().Id;
        static PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
        {
            new PointCm(x, y), new PointCm(x + width, y), new PointCm(x + width, y + height), new PointCm(x, y + height)
        });
        var rooms = new[]
        {
            new RoomModel("inspector-rectangle", floorId, Rectangle(0, 0, 1_000, 1_000), RoomRole.Entrance,
                null, "studio.room/manual", new RoomContent("Editable Room", Array.Empty<string>()), null),
            new RoomModel("inspector-neighbor", floorId, Rectangle(1_800, 0, 1_000, 1_000), RoomRole.Exit,
                null, "studio.room/manual", new RoomContent("Neighbor Room", Array.Empty<string>()), null)
        };
        var draft = blank.WithEditingState(rooms, rooms[0].Id, rooms[1].Id,
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(),
            2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var path = Path.Combine(temp.Path, "rectangle-inspector.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(draft));
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await viewModel.OpenPathAsync(path);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        viewModel.SelectRoom(rooms[0].Id);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.RoomInspectorSection.IsVisible, Is.True);
        Assert.That(window.RoomRectangleEditorPanel.IsVisible, Is.True);
        Assert.That(window.RoomRectangleXBox.Text, Is.EqualTo("0"));
        Assert.That(window.RoomRectangleWidthBox.Text, Is.EqualTo("1000"));
        var applyButtonLayout = BoundsInHost(window, window.ApplyRoomRectangleButton);
        var roomSectionLayout = BoundsInHost(window, window.RoomInspectorSection);
        var applyButtonCenter = window.ApplyRoomRectangleButton.TranslatePoint(
            new Point(window.ApplyRoomRectangleButton.Bounds.Width / 2, window.ApplyRoomRectangleButton.Bounds.Height / 2), window);
        Assert.That(applyButtonCenter, Is.Not.Null);
        window.ApplyRoomRectangleButton.Focus();
        window.MouseMove(applyButtonCenter!.Value, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(BoundsInHost(window, window.ApplyRoomRectangleButton), Is.EqualTo(applyButtonLayout),
            "Focusing or hovering a room action must not change its dimensions or location.");
        Assert.That(BoundsInHost(window, window.RoomInspectorSection), Is.EqualTo(roomSectionLayout));
        window.RoomRectangleXBox.Text = "100";
        window.RoomRectangleYBox.Text = "50";
        window.RoomRectangleWidthBox.Text = "1200";
        window.RoomRectangleHeightBox.Text = "900";
        await ClickAsync(window, window.ApplyRoomRectangleButton);

        var movedRoom = viewModel.Document!.Rooms.Single(room => room.Id == rooms[0].Id);
        Assert.That(movedRoom.Polygon.Vertices.Min(point => point.X), Is.EqualTo(100));
        Assert.That(movedRoom.Polygon.Vertices.Min(point => point.Y), Is.EqualTo(50));
        Assert.That(movedRoom.Polygon.Vertices.Max(point => point.X), Is.EqualTo(1_300));
        Assert.That(movedRoom.Polygon.Vertices.Max(point => point.Y), Is.EqualTo(950));
        Assert.That(viewModel.SelectedRoomId, Is.EqualTo(rooms[0].Id));
        Assert.That(window.RoomInspectorText.Text, Does.Contain("position 100, 50 cm").And.Contain("1200 × 900 cm"));

        viewModel.Undo();
        Assert.That(viewModel.Document!.Rooms.Single(room => room.Id == rooms[0].Id).Polygon.Vertices.Max(point => point.X), Is.EqualTo(1_000));
        Assert.That(window.RoomRectangleXBox.Text, Is.EqualTo("0"));
        viewModel.Redo();
        Assert.That(window.RoomRectangleXBox.Text, Is.EqualTo("100"));
        Assert.That(window.RoomInspectorText.Text, Does.Contain("position 100, 50 cm"));

        var beforeInvalid = codec.WriteCanonical(viewModel.Document!);
        window.RoomRectangleXBox.Text = "999500";
        window.RoomRectangleWidthBox.Text = "1200";
        await ClickAsync(window, window.ApplyRoomRectangleButton);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(beforeInvalid),
            "A rectangle outside the Core coordinate bounds is rejected atomically.");
        Assert.That(viewModel.StatusIsError, Is.True);
        Assert.That(viewModel.HasTechnicalDetails, Is.True);

        window.RoomRectangleXBox.Text = "100";
        window.RoomRectangleWidthBox.Text = "0";
        await ClickAsync(window, window.ApplyRoomRectangleButton);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(beforeInvalid));
        Assert.That(viewModel.StatusText, Does.Contain("positive width and height"));

        viewModel.MoveRoomVertexFromCanvas(rooms[0].Id, 1, new PointCm(700, 50));
        Assert.That(viewModel.CanEditSelectedRoomRectangle, Is.False);
        Assert.That(window.RoomRectangleEditorPanel.IsVisible, Is.False);
        Assert.That(window.RoomGeometryGroup.IsVisible, Is.True);
        Assert.That(window.RoomPolygonGeometryHint.IsVisible, Is.True,
            "Polygon rooms retain their existing map editing path and show the corresponding geometry cue.");
        Assert.That(window.RoomInspectorText.Text, Does.Contain("Polygon (4 vertices)").And.Contain("bounds"));

        await File.WriteAllBytesAsync(path, codec.WriteCanonical(viewModel.Document!));
        var reopened = TestSupport.CreateViewModel();
        await reopened.OpenPathAsync(path);
        Assert.That(reopened.SelectedRoomId, Is.Null);
        Assert.That(reopened.Document!.Rooms.Single(room => room.Id == rooms[0].Id).Polygon.Vertices,
            Is.EqualTo(viewModel.Document.Rooms.Single(room => room.Id == rooms[0].Id).Polygon.Vertices));
        var reopenedWindow = new MainWindow(Array.Empty<string>(), reopened);
        reopenedWindow.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.That(reopenedWindow.EmptyInspectorState.IsVisible, Is.True);
        Assert.That(reopenedWindow.RoomInspectorSection.IsVisible, Is.False);

        window.Close();
        reopenedWindow.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task UnifiedInspectorClearsSelectionWhenDungeonIsRegenerated()
    {
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        viewModel.GenerationProfile = DungeonGenerationProfile.Looped;
        viewModel.Seed = "42";
        await ClickAsync(window, window.GenerateButton);
        Assert.That(viewModel.Document!.Connections, Is.Not.Empty);
        viewModel.SelectedPassageId = viewModel.Document.Connections[0].Id;
        Assert.That(window.PassageInspectorSection.IsVisible, Is.True);

        viewModel.Seed = "43";
        await ClickAsync(window, window.RegenerateButton);

        Assert.That(viewModel.SelectedRoomId, Is.Null);
        Assert.That(viewModel.SelectedPassageId, Is.Null);
        Assert.That(window.EmptyInspectorState.IsVisible, Is.True);
        Assert.That(window.RoomInspectorSection.IsVisible, Is.False);
        Assert.That(window.PassageInspectorSection.IsVisible, Is.False);
        var regeneratedDocument = viewModel.Document!;
        var roomWithPassage = regeneratedDocument.Rooms.First(room => regeneratedDocument.Connections.Any(connection =>
            connection.FromRoomId == room.Id || connection.ToRoomId == room.Id));
        viewModel.SelectRoom(roomWithPassage.Id);
        var passageIndexes = regeneratedDocument.Connections.OrderBy(connection => connection.Id, StringComparer.Ordinal)
            .Select((connection, index) => (connection, index))
            .Where(item => item.connection.FromRoomId == roomWithPassage.Id || item.connection.ToRoomId == roomWithPassage.Id)
            .ToDictionary(item => item.connection.Id, item => item.index + 1, StringComparer.Ordinal);
        Assert.That(viewModel.RoomConnectionOptions.All(option => option.Label.StartsWith(
            "Passage " + passageIndexes[option.Id].ToString("D2", System.Globalization.CultureInfo.InvariantCulture) + " → ",
            StringComparison.Ordinal)), Is.True,
            "Regenerated passages use canonical ConnectionId ordering for labels.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task CorridorPathInspectorPreviewsAndCommitsManualRouteWithUndo()
    {
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        viewModel.GenerationProfile = DungeonGenerationProfile.Looped;
        viewModel.Seed = "42";
        await ClickAsync(window, window.GenerateButton);

        var connection = viewModel.Document!.Connections.FirstOrDefault(item =>
            viewModel.Document.Corridors.Single(corridor => corridor.ConnectionId == item.Id).Route.Bends.Count >= 2);
        Assert.That(connection, Is.Not.Null, "The looped spatial fixture has an editable orthogonal route.");
        viewModel.SelectedPassageId = connection!.Id;
        window.ToolButtons[EditorMapTool.EditCorridor].IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.PassageRouteBendsBox.Text, Is.Not.Empty);
        Assert.That(window.ToolButtons[EditorMapTool.EditCorridor].IsChecked, Is.True);
        await ClickAsync(window, window.PreviewPassageRouteButton);
        Assert.That(window.Canvas.ActiveCommandPreview, Is.Not.Null,
            "Path edits show a validated geometry preview without changing the document.");
        Assert.That(viewModel.Document.SchemaVersion, Is.EqualTo(2));

        await ClickAsync(window, window.ApplyPassageRouteButton);
        Assert.That(viewModel.Document.SchemaVersion, Is.EqualTo(3));
        Assert.That(viewModel.Document.Corridors.Single(item => item.ConnectionId == connection.Id).Route.Mode,
            Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(window.Canvas.ActiveCommandPreview, Is.Null);

        viewModel.Undo();
        Assert.That(viewModel.Document.SchemaVersion, Is.EqualTo(2));
        Assert.That(viewModel.Document.Corridors.Single(item => item.ConnectionId == connection.Id).Route.Mode,
            Is.EqualTo(CorridorRouteMode.Automatic));
        window.Close();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task CreateRoomTool_DraggingAcrossExistingRoomRejectsAtomicallyInMemory()
    {
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.GenerateButton);
        var original = viewModel.Document!;
        var bytes = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(original);
        var room = original.Rooms.First(item => item.Role == RoomRole.Room);
        var minX = room.Polygon.Vertices.Min(point => point.X);
        var maxX = room.Polygon.Vertices.Max(point => point.X);
        var minY = room.Polygon.Vertices.Min(point => point.Y);
        var maxY = room.Polygon.Vertices.Max(point => point.Y);
        var scene = viewModel.Scene!;
        Point? emptyStartLocal = null;
        var hitTolerance = 9 / window.Canvas.ZoomScale;
        for (var y = 24d; y < window.Canvas.Bounds.Height - 40 && emptyStartLocal == null; y += 24)
        {
            for (var x = 24d; x < window.Canvas.Bounds.Width - 24; x += 24)
            {
                var local = new Point(x, y);
                var world = window.Canvas.ToWorld(local);
                var snappedWorld = new PointCm(
                    checked((int)(Math.Round(world.X / 50d, MidpointRounding.AwayFromZero) * 50)),
                    checked((int)(Math.Round(world.Y / 50d, MidpointRounding.AwayFromZero) * 50)));
                if (SceneHitTest.RoomAt(scene, snappedWorld.X, snappedWorld.Y) != null
                    || SceneHitTest.PassageCandidatesAt(scene, world.X, world.Y, hitTolerance).Count > 0)
                    continue;
                emptyStartLocal = local;
                break;
            }
        }
        Assert.That(emptyStartLocal, Is.Not.Null,
            "The rejected-create regression starts in an empty map region rather than on an existing room.");
        var startResult = window.Canvas.TranslatePoint(emptyStartLocal!.Value, window);
        Assert.That(startResult, Is.Not.Null);
        var start = startResult!.Value;
        var end = CanvasPoint(window, scene, new PointCm((minX + maxX) / 2, (minY + maxY) / 2));
        window.ToolButtons[EditorMapTool.CreateRoom].IsChecked = true;
        Dispatcher.UIThread.RunJobs();

        window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseUp(end, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.That(window.Canvas.Tool, Is.EqualTo(EditorMapTool.CreateRoom));
        Assert.That(viewModel.Document!.Rooms.Count, Is.EqualTo(original.Rooms.Count));
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document), Is.EqualTo(bytes));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.CanUndo, Is.False);
        Assert.That(viewModel.StatusIsError, Is.True);

        window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
        viewModel.MapTool = EditorMapTool.Select;
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseUp(end, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document!.Rooms.Count, Is.EqualTo(original.Rooms.Count));
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document), Is.EqualTo(bytes));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task RoomGeometryTools_MoveResizeAndEditVertices_CommitOneUndoableGestureEach()
    {
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.GenerateButton);

        var sourceScene = viewModel.Scene!;
        viewModel.CreateRoomFromCanvas(
            new PointCm(sourceScene.MaxX + 1_000, sourceScene.MaxY + 1_000),
            new PointCm(sourceScene.MaxX + 1_600, sourceScene.MaxY + 1_600));
        var roomId = viewModel.Document!.Rooms.Last().Id;
        viewModel.SelectRoom(roomId);
        window.Canvas.FitToBounds();

        var codec = new Dungeon.ProjectFiles.ProjectJsonCodec();
        var beforeMove = codec.WriteCanonical(viewModel.Document!);
        var original = viewModel.Document.Rooms.Single(item => item.Id == roomId);
        var minX = original.Polygon.Vertices.Min(point => point.X);
        var maxX = original.Polygon.Vertices.Max(point => point.X);
        var minY = original.Polygon.Vertices.Min(point => point.Y);
        var maxY = original.Polygon.Vertices.Max(point => point.Y);
        var moveStart = new PointCm(minX + 300, minY + 300);
        var moveEnd = new PointCm(moveStart.X + 250, moveStart.Y);
        viewModel.MapTool = EditorMapTool.MoveRoom;
        window.Canvas.FitToBounds();
        var offsetBeforeMove = window.Canvas.ViewOffset;
        var moveScene = viewModel.Scene!;
        DragMap(window, CanvasPoint(window, moveScene, moveStart), CanvasPoint(window, moveScene, moveEnd));
        Assert.That(window.Canvas.HasActiveGesture, Is.False, "Room movement must finish on pointer release.");

        var moved = viewModel.Document!.Rooms.Single(item => item.Id == roomId);
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(offsetBeforeMove), "Moving a room must not move the viewport.");
        Assert.That(moved.Polygon.Vertices, Is.EqualTo(original.Polygon.Vertices.Select(point => new PointCm(point.X + 250, point.Y))));
        Assert.That(viewModel.CanUndo, Is.True);
        var afterMove = codec.WriteCanonical(viewModel.Document);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(beforeMove));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(afterMove));

        viewModel.MapTool = EditorMapTool.ResizeRoom;
        window.Canvas.FitToBounds();
        var offsetBeforeResize = window.Canvas.ViewOffset;
        var beforeResize = codec.WriteCanonical(viewModel.Document!);
        var roomBeforeResize = viewModel.Document.Rooms.Single(item => item.Id == roomId);
        var cornerIndex = Array.FindIndex(roomBeforeResize.Polygon.Vertices.ToArray(),
            point => point.X == roomBeforeResize.Polygon.Vertices.Max(vertex => vertex.X)
                && point.Y == roomBeforeResize.Polygon.Vertices.Max(vertex => vertex.Y));
        var corner = roomBeforeResize.Polygon.Vertices[cornerIndex];
        var resizeScene = viewModel.Scene!;
        DragMap(window, CanvasPoint(window, resizeScene, corner),
            CanvasPoint(window, resizeScene, new PointCm(corner.X + 250, corner.Y)));
        Assert.That(window.Canvas.HasActiveGesture, Is.False, "Room resizing must finish on pointer release.");

        var resized = viewModel.Document!.Rooms.Single(item => item.Id == roomId);
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(offsetBeforeResize), "Resizing a room must not move the viewport.");
        Assert.That(resized.Polygon.Vertices.Max(point => point.X), Is.EqualTo(roomBeforeResize.Polygon.Vertices.Max(point => point.X) + 250));
        Assert.That(resized.Polygon.Vertices.Max(point => point.Y), Is.EqualTo(roomBeforeResize.Polygon.Vertices.Max(point => point.Y)));
        Assert.That(resized.Polygon.Vertices.Count, Is.EqualTo(4));
        Assert.That(viewModel.CanUndo, Is.True);
        var afterResize = codec.WriteCanonical(viewModel.Document);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(beforeResize));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(afterResize));

        viewModel.MapTool = EditorMapTool.EditVertices;
        Dispatcher.UIThread.RunJobs();
        window.Canvas.FitToBounds();
        Dispatcher.UIThread.RunJobs();
        var beforeVertexEdit = codec.WriteCanonical(viewModel.Document!);
        var roomBeforeVertexEdit = viewModel.Document.Rooms.Single(item => item.Id == roomId);
        var vertexIndex = Array.FindIndex(roomBeforeVertexEdit.Polygon.Vertices.ToArray(),
            point => point.X == roomBeforeVertexEdit.Polygon.Vertices.Max(vertex => vertex.X)
                && point.Y == roomBeforeVertexEdit.Polygon.Vertices.Max(vertex => vertex.Y));
        var vertex = roomBeforeVertexEdit.Polygon.Vertices[vertexIndex];
        var vertexScene = viewModel.Scene!;
        const int dragDistanceCm = 250;
        var vertexTarget = new PointCm(vertex.X + dragDistanceCm, vertex.Y + dragDistanceCm);
        var vertexStartScreen = CanvasPoint(window, vertexScene, vertex);
        var vertexTargetScreen = CanvasPoint(window, vertexScene, vertexTarget);
        var handleOffset = new Vector(12, 9);
        var viewOffsetBeforeVertexEdit = window.Canvas.ViewOffset;
        DragMap(window, vertexStartScreen + handleOffset, vertexTargetScreen + handleOffset);
        Assert.That(window.Canvas.HasActiveGesture, Is.False, "Vertex editing must finish on pointer release.");

        var edited = viewModel.Document!.Rooms.Single(item => item.Id == roomId);
        var actualVertex = edited.Polygon.Vertices[vertexIndex];
        Assert.That(actualVertex, Is.EqualTo(vertexTarget),
            $"Vertex drag mismatch: expected ({vertexTarget.X},{vertexTarget.Y}), actual ({actualVertex.X},{actualVertex.Y}); "
            + $"start ({vertex.X},{vertex.Y}); "
            + $"drag {dragDistanceCm} cm from screen ({vertexStartScreen.X:F2},{vertexStartScreen.Y:F2}) "
            + $"to ({vertexTargetScreen.X:F2},{vertexTargetScreen.Y:F2}); canvas {window.Canvas.Bounds}; "
            + $"selected room {viewModel.SelectedRoomId ?? "<none>"}; status '{viewModel.StatusText}'.");
        Assert.That(edited.Polygon.Vertices, Is.Not.EqualTo(roomBeforeVertexEdit.Polygon.Vertices));
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(viewOffsetBeforeVertexEdit), "Dragging a geometry handle must never pan the map.");
        Assert.That(viewModel.CanUndo, Is.True);
        var afterVertexEdit = codec.WriteCanonical(viewModel.Document);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(beforeVertexEdit));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(afterVertexEdit));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task IrregularVertexDragStopsAtClosestValidGeometryAndKeepsOneUndoStep()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.NewBlankButton);

        viewModel.CreateRoomFromCanvas(new PointCm(0, 0), new PointCm(1_200, 1_200));
        var editedRoomId = viewModel.SelectedRoomId!;
        viewModel.MoveRoomVertexFromCanvas(editedRoomId, 2, new PointCm(300, 600));
        var irregular = viewModel.Document!.Rooms.Single(room => room.Id == editedRoomId);
        Assert.That(irregular.Polygon.Vertices.Count, Is.EqualTo(4));
        Assert.That(PolygonGeometry.IsSimple(irregular.Polygon), Is.True);

        viewModel.CreateRoomFromCanvas(new PointCm(450, 650), new PointCm(950, 1_150));
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty, "The obstacle must begin clear of the irregular room.");
        viewModel.SelectRoom(editedRoomId);
        viewModel.MapTool = EditorMapTool.EditVertices;
        window.Canvas.FitToBounds();
        var beforeDrag = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        var scene = viewModel.Scene!;
        var vertex = viewModel.Document.Rooms.Single(room => room.Id == editedRoomId).Polygon.Vertices[2];
        var requested = new PointCm(800, 900);
        var startScreen = CanvasPoint(window, scene, vertex);
        var requestedScreen = CanvasPoint(window, scene, requested);
        var viewOffset = window.Canvas.ViewOffset;

        window.MouseDown(startScreen, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(requestedScreen, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        var preview = window.Canvas.ActiveGeometryPreview;
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.IsConstrained, Is.True, "The invalid target should preview the closest valid position.");
        Assert.That(preview.IsBlocked, Is.False);
        Assert.That(preview.Message, Does.Contain("closest valid position"));
        Assert.That(preview.Message, Does.Contain("Rooms"), "The preview should explain the geometry constraint.");
        Assert.That(DungeonValidator.Validate(preview.Candidate), Is.Empty, "The preview must retain authoritative physical validity.");
        var previewVertex = preview.Candidate.Rooms.Single(room => room.Id == editedRoomId).Polygon.Vertices[2];
        Assert.That(previewVertex.X, Is.LessThan(450), "The edited outline must stop before the obstacle.");
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(viewOffset), "Vertex movement must never pan the viewport.");

        window.MouseUp(requestedScreen, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.HasActiveGesture, Is.False, "Pointer release must end the geometry gesture.");
        var afterDrag = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        Assert.That(afterDrag, Is.Not.EqualTo(beforeDrag));
        Assert.That(viewModel.StatusText, Does.Contain("closest valid edit was committed"));
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeDrag));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(afterDrag));

        var beforeSecondDrag = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        var currentVertex = viewModel.Document.Rooms.Single(room => room.Id == editedRoomId).Polygon.Vertices[2];
        var blockedStart = CanvasPoint(window, viewModel.Scene!, currentVertex);
        var blockedEnd = CanvasPoint(window, viewModel.Scene!, requested);
        window.MouseDown(blockedStart, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(blockedEnd, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        var secondPreview = window.Canvas.ActiveGeometryPreview!;
        Assert.That(secondPreview.IsConstrained, Is.True);
        Assert.That(secondPreview.IsBlocked, Is.False,
            "A short continuation along the user's drag path still has a valid reachable position.");
        Assert.That(DungeonValidator.Validate(secondPreview.Candidate), Is.Empty);
        window.MouseUp(blockedEnd, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.HasActiveGesture, Is.False);
        Assert.That(viewModel.StatusText, Does.Contain("closest valid edit was committed"));
        var afterSecondDrag = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        Assert.That(afterSecondDrag, Is.Not.EqualTo(beforeSecondDrag));
        Assert.That(DungeonValidator.Validate(viewModel.Document!), Is.Empty);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(afterDrag),
            "A second completed gesture must add exactly one undo step.");
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(afterSecondDrag));

        var beforeBlocked = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        var noOpPreview = viewModel.PreviewGeometryEditFromCanvas(new MoveRoomCommand(editedRoomId, 0, 0))!;
        Assert.That(noOpPreview.IsNoOp, Is.True);
        var undoBeforeNoOp = viewModel.CanUndo;
        var dirtyBeforeNoOp = viewModel.IsDirty;
        viewModel.CommitGeometryEditFromCanvas(noOpPreview);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeBlocked));
        Assert.That(viewModel.CanUndo, Is.EqualTo(undoBeforeNoOp), "A no-op gesture must not add an Undo entry.");
        Assert.That(viewModel.IsDirty, Is.EqualTo(dirtyBeforeNoOp), "A no-op gesture must preserve dirty state.");

        var blockedRoom = viewModel.Document.Rooms.Single(room => room.Id == editedRoomId);
        var oversizedVertices = blockedRoom.Polygon.Vertices.ToArray();
        oversizedVertices[2] = new PointCm(oversizedVertices[2].X + 30_000, oversizedVertices[2].Y);
        var blockedPreview = viewModel.PreviewGeometryEditFromCanvas(
            new EditRoomVerticesCommand(editedRoomId, new PolygonCm(oversizedVertices)))!;
        Assert.That(blockedPreview.IsBlocked, Is.True);
        Assert.That(blockedPreview.Command, Is.Null);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(blockedPreview.Candidate), Is.EqualTo(beforeBlocked));
        var undoBeforeBlocked = viewModel.CanUndo;
        var dirtyBeforeBlocked = viewModel.IsDirty;
        viewModel.CommitGeometryEditFromCanvas(blockedPreview);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeBlocked));
        Assert.That(viewModel.CanUndo, Is.EqualTo(undoBeforeBlocked), "A blocked edit must not add an Undo entry.");
        Assert.That(viewModel.IsDirty, Is.EqualTo(dirtyBeforeBlocked), "A blocked edit must preserve dirty state.");
        Assert.That(viewModel.StatusText, Does.Contain("map remains unchanged"));
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(afterDrag),
            "The rejected drag must not insert an extra no-op command into Undo history.");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task VertexHandleHitTargetRemainsScreenSizedAcrossZoomLevels()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.NewBlankButton);
        viewModel.CreateRoomFromCanvas(new PointCm(0, 0), new PointCm(1_200, 1_200));
        var roomId = viewModel.SelectedRoomId!;
        viewModel.SelectRoom(roomId);
        viewModel.MapTool = EditorMapTool.EditVertices;
        window.Canvas.FitToBounds();
        Dispatcher.UIThread.RunJobs();

        var codec = new Dungeon.ProjectFiles.ProjectJsonCodec();
        var original = codec.WriteCanonical(viewModel.Document!);
        var viewportCenter = window.Canvas.TranslatePoint(
            new Point(window.Canvas.Bounds.Width / 2, window.Canvas.Bounds.Height / 2), window)!.Value;
        var zoomHandleAnchor = CanvasPoint(window, viewModel.Scene!,
            viewModel.Document!.Rooms.Single(room => room.Id == roomId).Polygon.Vertices[2]);

        void CheckHandleTarget(string zoomDescription)
        {
            var vertex = viewModel.Document!.Rooms.Single(room => room.Id == roomId).Polygon.Vertices[2];
            var handle = CanvasPoint(window, viewModel.Scene!, vertex);
            var pointerStart = handle + new Vector(12, 9); // Inside the 20 px hit radius, outside the visible marker.
            var dragPixels = Math.Max(8, window.Canvas.ZoomScale * 55 + 2);
            var pointerEnd = pointerStart + new Vector(dragPixels, 0);
            var viewportBefore = window.Canvas.ViewOffset;

            window.MouseDown(pointerStart, MouseButton.Left, RawInputModifiers.None);
            window.MouseMove(pointerEnd, RawInputModifiers.LeftMouseButton);
            Dispatcher.UIThread.RunJobs();
            Assert.That(window.Canvas.ActiveGeometryPreview, Is.Not.Null,
                $"The same screen-space target must grab a real vertex handle at {zoomDescription} zoom "
                + $"(scale={window.Canvas.ZoomScale:F4}, gesture={window.Canvas.ActiveGestureKind}, "
                + $"start={pointerStart}, end={pointerEnd}, vertex={handle}).");
            Assert.That(window.Canvas.ViewOffset, Is.EqualTo(viewportBefore),
                "Editing a vertex handle must not move the viewport.");

            window.Canvas.CancelCurrentGesture();
            Assert.That(window.Canvas.HasActiveGesture, Is.False, "Cancel must release pointer capture.");
            window.MouseUp(pointerEnd, MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(original),
                "Canceling a preview must leave the project unchanged.");
        }

        for (var index = 0; index < 8; index++)
            window.MouseWheel(zoomHandleAnchor, new Vector(0, 1), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.ZoomScale, Is.EqualTo(0.8).Within(0.001));
        CheckHandleTarget("close");

        for (var index = 0; index < 20; index++)
            window.MouseWheel(viewportCenter, new Vector(0, -1), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.ZoomScale, Is.LessThan(0.1));
        CheckHandleTarget("far");

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public void DirectorySelection_PreservesLowZoomAndOnlyPansWhenTheSelectedEntityIsOffscreen()
    {
        var canvas = new MapCanvas { GridVisible = false };
        var window = new Window { Width = 1_000, Height = 700, Content = canvas };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            static PolygonPaint Room(string id, int x) => new(id, new[]
            {
                new PointCm(x, 250_000), new PointCm(x + 1_000, 250_000),
                new PointCm(x + 1_000, 251_000), new PointCm(x, 251_000)
            }, "#dddddd", isCorridor: false);
            var oversizedRoom = new PolygonPaint("oversized-room", new[]
            {
                new PointCm(100_000, 100_000), new PointCm(900_000, 100_000),
                new PointCm(900_000, 400_000), new PointCm(100_000, 400_000)
            }, "#dddddd", isCorridor: false);

            var scene = new MapScene("#ffffff", "#cccccc",
                new[]
                {
                    Room("offscreen-room", 0), Room("visible-left", 300_000), Room("visible-right", 700_000),
                    Room("within-margin-left", 254_000), Room("within-margin-right", 746_000), oversizedRoom
                },
                Array.Empty<WallStroke>(), Array.Empty<DoorGlyph>(), Array.Empty<RoomLabel>(),
                0, 0, 1_000_000, 500_000);
            canvas.SetScene(scene, null, null, fit: true);
            Dispatcher.UIThread.RunJobs();
            Assert.That(canvas.ZoomScale, Is.EqualTo(0.002), "A wide world exercises the minimum accepted zoom.");

            canvas.SetSelectionOnly("visible-left", null, reveal: true);
            var scaleBeforeVisibleSelection = canvas.ZoomScale;
            var offsetBeforeVisibleSelection = canvas.ViewOffset;
            canvas.SetSelectionOnly("visible-right", null, reveal: true);
            Assert.That(canvas.ZoomScale, Is.EqualTo(scaleBeforeVisibleSelection),
                "Selecting another visible room at minimum zoom does not refit or change scale.");
            Assert.That(canvas.ViewOffset, Is.EqualTo(offsetBeforeVisibleSelection),
                "A visible selection leaves the viewport pan unchanged.");

            canvas.SetSelectionOnly("within-margin-left", null, reveal: true);
            Assert.That(canvas.ViewOffset, Is.EqualTo(offsetBeforeVisibleSelection),
                "A fully visible room inside the 16-pixel reveal margin does not pan the camera.");
            canvas.SetSelectionOnly("within-margin-right", null, reveal: true);
            Assert.That(canvas.ViewOffset, Is.EqualTo(offsetBeforeVisibleSelection),
                "A fully visible room inside the opposite reveal margin does not pan the camera.");

            canvas.SetSelectionOnly("offscreen-room", null, reveal: true);
            Assert.That(canvas.ZoomScale, Is.EqualTo(scaleBeforeVisibleSelection),
                "Revealing an offscreen room preserves zoom.");
            Assert.That(canvas.ViewOffset, Is.Not.EqualTo(offsetBeforeVisibleSelection),
                "Revealing an offscreen room adjusts pan only.");
            var roomFill = scene.Fills.Single(fill => fill.OwnerId == "offscreen-room");
            var projected = roomFill.Points.Select(canvas.WorldToCanvasPoint).ToArray();
            Assert.That(projected.Min(point => point.X), Is.GreaterThanOrEqualTo(15.9));
            Assert.That(projected.Max(point => point.X), Is.LessThanOrEqualTo(canvas.Bounds.Width - 15.9));
            Assert.That(projected.Min(point => point.Y), Is.GreaterThanOrEqualTo(15.9));
            Assert.That(projected.Max(point => point.Y), Is.LessThanOrEqualTo(canvas.Bounds.Height - 15.9));

            canvas.SetScene(scene, null, null, fit: true);
            canvas.SetSelectionOnly("oversized-room", null, reveal: false);
            var oversizedPanStart = canvas.TranslatePoint(new Point(50, 50), window);
            var oversizedPanEnd = canvas.TranslatePoint(new Point(150, 120), window);
            Assert.That(oversizedPanStart, Is.Not.Null);
            Assert.That(oversizedPanEnd, Is.Not.Null);
            window.MouseDown(oversizedPanStart!.Value, MouseButton.Middle, RawInputModifiers.None);
            window.MouseMove(oversizedPanEnd!.Value, RawInputModifiers.MiddleMouseButton);
            window.MouseUp(oversizedPanEnd.Value, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            var shiftedOversizedBounds = oversizedRoom.Points.Select(canvas.WorldToCanvasPoint).ToArray();
            Assert.That(Math.Abs((shiftedOversizedBounds.Min(point => point.X) + shiftedOversizedBounds.Max(point => point.X)) / 2
                - canvas.Bounds.Width / 2), Is.GreaterThan(1),
                "The oversized target begins displaced horizontally.");
            Assert.That(Math.Abs((shiftedOversizedBounds.Min(point => point.Y) + shiftedOversizedBounds.Max(point => point.Y)) / 2
                - canvas.Bounds.Height / 2), Is.GreaterThan(1),
                "The oversized target begins displaced vertically.");
            canvas.SetSelectionOnly("oversized-room", null, reveal: true);
            Assert.That(canvas.ZoomScale, Is.EqualTo(scaleBeforeVisibleSelection),
                "An oversized selection is centered without changing zoom.");
            var oversizedBounds = oversizedRoom.Points.Select(canvas.WorldToCanvasPoint).ToArray();
            Assert.That((oversizedBounds.Min(point => point.X) + oversizedBounds.Max(point => point.X)) / 2,
                Is.EqualTo(canvas.Bounds.Width / 2).Within(0.01),
                "An entity wider than the viewport is centered instead of auto-fitted.");
            Assert.That((oversizedBounds.Min(point => point.Y) + oversizedBounds.Max(point => point.Y)) / 2,
                Is.EqualTo(canvas.Bounds.Height / 2).Within(0.01),
                "An oversized entity is centered on both axes when its bounds exceed either viewport dimension.");

            var draftSplineScene = new MapScene("#ffffff", "#cccccc", Array.Empty<PolygonPaint>(),
                Array.Empty<WallStroke>(), Array.Empty<DoorGlyph>(), Array.Empty<RoomLabel>(),
                0, 0, 1_000_000, 500_000, splineCenterlines: new[]
                {
                    new SplineCenterlinePath("draft-spline", new[]
                    {
                        new PointHalfCm(0, 500_000), new PointHalfCm(4_000, 500_000)
                    }, hasReliableFootprint: false, isApproximate: false, visualWidthCm: 100, fillColor: "#8c6b47")
                });
            canvas.SetScene(draftSplineScene, null, null, fit: true);
            Dispatcher.UIThread.RunJobs();
            Assert.That(canvas.ZoomScale, Is.EqualTo(0.002));
            var splineScaleBeforeSelection = canvas.ZoomScale;
            var splineOffsetBeforeSelection = canvas.ViewOffset;
            canvas.SetSelectionOnly(null, "draft-spline", reveal: true);
            Assert.That(canvas.ZoomScale, Is.EqualTo(splineScaleBeforeSelection),
                "A Draft spline without a reliable polygon footprint is revealed without zooming.");
            Assert.That(canvas.ViewOffset, Is.Not.EqualTo(splineOffsetBeforeSelection),
                "The Draft spline centerline is used as the view-only reveal envelope.");
            var spline = draftSplineScene.SplineCenterlines.Single();
            var splinePoints = spline.Points.Select(canvas.WorldToCanvasPoint).ToArray();
            Assert.That(splinePoints.Min(point => point.X), Is.GreaterThanOrEqualTo(14.9),
                "The approximate spline envelope is brought into the canvas view.");
            Assert.That(splinePoints.Max(point => point.X), Is.LessThanOrEqualTo(canvas.Bounds.Width - 14.9));
        }
        finally
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public void ViewportAdapter_ReanchorsAtTheLowerClampBeforeHalfCentimetreSnap()
    {
        var canvas = new MapCanvas { GridVisible = false };
        var window = new Window { Width = 1_000, Height = 700, Content = canvas };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var scene = new MapScene("#ffffff", "#cccccc", Array.Empty<PolygonPaint>(),
                Array.Empty<WallStroke>(), Array.Empty<DoorGlyph>(), Array.Empty<RoomLabel>(),
                -200_000, -200_000, 200_000, 200_000, 100);
            canvas.SetScene(scene, null, null, fit: true);
            Dispatcher.UIThread.RunJobs();

            Assert.That(canvas.Bounds.Width / 2, Is.EqualTo(500));
            Assert.That(canvas.ZoomScale, Is.EqualTo(0.002));

            var panStart = new Point(20, 20);
            var panEnd = panStart + new Vector(200.0005, 0);
            window.MouseDown(panStart, MouseButton.Middle, RawInputModifiers.None);
            window.MouseMove(panEnd, RawInputModifiers.MiddleMouseButton);
            window.MouseUp(panEnd, MouseButton.Middle, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();

            Assert.That(canvas.ViewOffset.X, Is.EqualTo(200.0005));
            var panBeforeReanchor = canvas.ViewOffset.X;
            var centerY = canvas.Bounds.Height / 2;
            canvas.ZoomAt(new Point(89d / 3, centerY), 0.5);

            Assert.That(canvas.ZoomScale, Is.EqualTo(0.002));
            Assert.That(canvas.ViewOffset.X, Is.Not.EqualTo(panBeforeReanchor),
                "A zoom request clamped to the current scale must still recalculate pan.");

            var clickWorld = canvas.ToWorld(new Point(700, centerY));
            Assert.That(Math.Round(clickWorld.X / 0.5), Is.EqualTo(-1),
                "The legacy equal-scale reanchor keeps the half-centimetre midpoint on the negative side.");
            Assert.That(Math.Round((700 - 500 - panBeforeReanchor) / 0.002 / 0.5), Is.EqualTo(0),
                "Skipping pan recalculation would change the same click to zero.");
        }
        finally
        {
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task DoorHandleDrag_UpdatesPassagePreviewAndCommitsOneUndoableGesture()
    {
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        await ClickAsync(window, window.GenerateButton);

        var document = viewModel.Document!;
        var doorGlyph = viewModel.Scene!.Doors.FirstOrDefault(item => item.CanMoveHandle);
        Assert.That(doorGlyph, Is.Not.Null, "Generated passage doors should expose draggable handles.");
        viewModel.SelectedPassageId = doorGlyph!.ConnectionId;
        viewModel.MapTool = EditorMapTool.EditVertices;
        window.Canvas.FitToBounds();

        var door = document.Doors.Single(item => item.Id == doorGlyph.Id);
        var room = document.Rooms.Single(item => item.Id == door.RoomId);
        var vertical = door.A.X == door.B.X;
        var lowerBound = vertical ? room.Polygon.Vertices.Min(point => point.Y) : room.Polygon.Vertices.Min(point => point.X);
        var upperBound = vertical ? room.Polygon.Vertices.Max(point => point.Y) : room.Polygon.Vertices.Max(point => point.X);
        var doorLow = vertical ? Math.Min(door.A.Y, door.B.Y) : Math.Min(door.A.X, door.B.X);
        var doorHigh = vertical ? Math.Max(door.A.Y, door.B.Y) : Math.Max(door.A.X, door.B.X);
        var positiveRoom = upperBound - doorHigh - 1;
        var negativeRoom = doorLow - lowerBound - 1;
        var canMovePositive = positiveRoom >= 50;
        var step = (int)(Math.Min(100, canMovePositive ? positiveRoom : negativeRoom) / 50 * 50);
        Assert.That(step, Is.GreaterThanOrEqualTo(50));
        var sign = canMovePositive ? 1 : -1;
        var center = new PointCm((door.A.X + door.B.X) / 2, (door.A.Y + door.B.Y) / 2);
        var target = vertical ? new PointCm(center.X, center.Y + step * sign) : new PointCm(center.X + step * sign, center.Y);
        var before = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(document);
        var startPoint = CanvasPoint(window, viewModel.Scene!, center);
        var targetPoint = CanvasPoint(window, viewModel.Scene!, target);

        window.MouseDown(startPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(targetPoint, RawInputModifiers.LeftMouseButton);
        window.Canvas.CancelCurrentGesture();
        window.MouseUp(targetPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(before));
        Assert.That(viewModel.CanUndo, Is.False);

        window.MouseDown(startPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(targetPoint, RawInputModifiers.LeftMouseButton);
        window.MouseUp(targetPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        var movedDoor = viewModel.Document!.Doors.Single(item => item.Id == door.Id);
        Assert.That(movedDoor.A, Is.EqualTo(new PointCm(door.A.X + (vertical ? 0 : step * sign), door.A.Y + (vertical ? step * sign : 0))));
        Assert.That(movedDoor.B, Is.EqualTo(new PointCm(door.B.X + (vertical ? 0 : step * sign), door.B.Y + (vertical ? step * sign : 0))));
        Assert.That(viewModel.Document.Corridors.Single(item => item.Id == document.Corridors.Single(corridor => corridor.ConnectionId == doorGlyph.ConnectionId).Id)
            .Polygon.Vertices, Is.Not.EqualTo(document.Corridors.Single(corridor => corridor.ConnectionId == doorGlyph.ConnectionId).Polygon.Vertices));
        Assert.That(viewModel.CanUndo, Is.True);
        var selectedConnection = document.Connections.Single(item => item.Id == doorGlyph.ConnectionId);
        var doorFieldText = door.RoomId == selectedConnection.FromRoomId
            ? window.PassageRoomADoorBox.Text
            : window.PassageRoomBDoorBox.Text;
        Assert.That(doorFieldText, Does.Contain(movedDoor.A.X + "," + movedDoor.A.Y));
        var after = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document);

        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(before));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(after));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task DoorHandleDragRelocatesPortalAcrossRoomWallsWithValidatedPreview()
    {
        using var temp = new TempDirectory();
        var codec = new ProjectJsonCodec();
        var blank = new StudioProjectService(codec).CreateBlank();
        var floorId = blank.Floors.Single().Id;
        static PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
        {
            new PointCm(x, y), new PointCm(x + width, y), new PointCm(x + width, y + height), new PointCm(x, y + height)
        });
        var rooms = new[]
        {
            new RoomModel("ui-relocate-a", floorId, Rectangle(0, 0, 1_000, 4_000), RoomRole.Entrance,
                null, "studio.room/manual", new RoomContent("North Hall", Array.Empty<string>()), null),
            new RoomModel("ui-relocate-b", floorId, Rectangle(2_500, 0, 1_000, 4_000), RoomRole.Exit,
                null, "studio.room/manual", new RoomContent("South Hall", Array.Empty<string>()), null)
        };
        var draft = blank.WithEditingState(rooms, rooms[0].Id, rooms[1].Id,
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(),
            2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var session = new EditorSession(codec);
        Assert.That(session.Replace(session.Snapshot.Revision, draft, asSaved: true).Success, Is.True);
        var create = new CreateConnectionCommand(rooms[0].Id, rooms[1].Id,
            "ui-relocate-connection", "ui-relocate-corridor", "ui-relocate-door-a", "ui-relocate-door-b");
        var created = session.Apply(session.Snapshot.Revision, create);
        Assert.That(created.Success, Is.True, string.Join(Environment.NewLine, created.Diagnostics));
        var createdDocument = created.Value!.Document!;
        var connection = createdDocument.Connections.Single(item => item.Id == create.ConnectionId);
        var fromDoor = createdDocument.Doors.Single(door => door.RoomId == connection.FromRoomId);
        var toDoor = createdDocument.Doors.Single(door => door.RoomId == connection.ToRoomId);
        static PointCm DoorCenter(DoorModel door) => new((door.A.X + door.B.X) / 2, (door.A.Y + door.B.Y) / 2);
        var fromCenter = DoorCenter(fromDoor);
        var toCenter = DoorCenter(toDoor);
        var authoredBends = new[]
        {
            new PointCm(fromCenter.X + 150, fromCenter.Y),
            new PointCm(fromCenter.X + 150, 500),
            new PointCm(toCenter.X - 102, 500),
            new PointCm(toCenter.X - 102, toCenter.Y)
        };
        var routeEdit = session.Apply(created.Value.Revision,
            new SetCorridorRouteCommand(connection.Id, authoredBends));
        Assert.That(routeEdit.Success, Is.True, string.Join(Environment.NewLine, routeEdit.Diagnostics));
        var original = routeEdit.Value!.Document!;
        var originalBends = original.Corridors.Single(item => item.ConnectionId == connection.Id).Route.Bends.ToArray();
        var originalBytes = codec.WriteCanonical(original);
        var sourcePath = Path.Combine(temp.Path, "portal-relocation.dungeon.json");
        File.WriteAllBytes(sourcePath, originalBytes);

        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await viewModel.OpenPathAsync(sourcePath);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        viewModel.SelectedPassageId = create.ConnectionId;
        viewModel.MapTool = EditorMapTool.EditVertices;
        window.Canvas.FitToBounds();

        var movingDoor = original.Doors.Single(door => door.RoomId == rooms[0].Id);
        var oppositeDoor = original.Doors.Single(door => door.Id != movingDoor.Id);
        var start = new PointCm((movingDoor.A.X + movingDoor.B.X) / 2, (movingDoor.A.Y + movingDoor.B.Y) / 2);
        var target = new PointCm(500, 4_000);
        var startPoint = CanvasPoint(window, viewModel.Scene!, start);
        var targetPoint = CanvasPoint(window, viewModel.Scene!, target);

        window.MouseDown(startPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(targetPoint, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();
        var preview = window.Canvas.ActiveGeometryPreview;
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.IsBlocked, Is.False, preview.Message);
        var previewRoute = preview.Candidate.Corridors.Single(item => item.ConnectionId == connection.Id).Route;
        Assert.That(previewRoute.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(previewRoute.Bends.TakeLast(originalBends.Length), Is.EqualTo(originalBends));
        Assert.That(preview.Candidate.Doors.Single(door => door.Id == movingDoor.Id).A, Is.EqualTo(new PointCm(400, 4_000)));
        Assert.That(preview.Candidate.Doors.Single(door => door.Id == movingDoor.Id).B, Is.EqualTo(new PointCm(600, 4_000)));
        Assert.That(preview.Candidate.Doors.Single(door => door.Id == oppositeDoor.Id).A, Is.EqualTo(oppositeDoor.A));

        window.MouseUp(targetPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        var updated = viewModel.Document!;
        var relocatedDoor = updated.Doors.Single(door => door.Id == movingDoor.Id);
        Assert.That(relocatedDoor.A, Is.EqualTo(new PointCm(400, 4_000)));
        Assert.That(relocatedDoor.B, Is.EqualTo(new PointCm(600, 4_000)));
        Assert.That(updated.Doors.Single(door => door.Id == oppositeDoor.Id).B, Is.EqualTo(oppositeDoor.B));
        Assert.That(updated.Corridors.Single(corridor => corridor.Id == "ui-relocate-corridor").Polygon.Vertices,
            Is.Not.EqualTo(original.Corridors.Single().Polygon.Vertices));
        var updatedRoute = updated.Corridors.Single(item => item.ConnectionId == connection.Id).Route;
        Assert.That(updatedRoute.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(updatedRoute.Bends.TakeLast(originalBends.Length), Is.EqualTo(originalBends));
        Assert.That(DungeonValidator.Validate(updated), Is.Empty);
        var updatedBytes = codec.WriteCanonical(updated);
        await TestSupport.ExecuteAsync(viewModel.UndoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes));
        await TestSupport.ExecuteAsync(viewModel.RedoCommand);
        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(updatedBytes));
        await TestSupport.ExecuteAsync(viewModel.SaveCommand);
        var reopenedViewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await reopenedViewModel.OpenPathAsync(sourcePath);
        var reopenedRoute = reopenedViewModel.Document!.Corridors.Single(item => item.ConnectionId == connection.Id).Route;
        Assert.That(reopenedRoute.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(reopenedRoute.Bends, Is.EqualTo(updatedRoute.Bends));
        Assert.That(reopenedViewModel.Document.Doors.Single(item => item.Id == oppositeDoor.Id).A, Is.EqualTo(oppositeDoor.A));

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task DoorHandleDragRejectsIncompatibleManualRouteAndShowsItsReason()
    {
        using var temp = new TempDirectory();
        var codec = new ProjectJsonCodec();
        var blank = new StudioProjectService(codec).CreateBlank();
        var floorId = blank.Floors.Single().Id;
        static PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
        {
            new PointCm(x, y), new PointCm(x + width, y), new PointCm(x + width, y + height), new PointCm(x, y + height)
        });
        var rooms = new[]
        {
            new RoomModel("ui-reject-a", floorId, Rectangle(0, 0, 1_000, 4_000), RoomRole.Entrance,
                null, "studio.room/manual", new RoomContent("North Hall", Array.Empty<string>()), null),
            new RoomModel("ui-reject-b", floorId, Rectangle(2_500, 0, 1_000, 4_000), RoomRole.Exit,
                null, "studio.room/manual", new RoomContent("South Hall", Array.Empty<string>()), null)
        };
        var draft = blank.WithEditingState(rooms, rooms[0].Id, rooms[1].Id,
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(),
            2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var session = new EditorSession(codec);
        Assert.That(session.Replace(session.Snapshot.Revision, draft, asSaved: true).Success, Is.True);
        var create = new CreateConnectionCommand(rooms[0].Id, rooms[1].Id,
            "ui-reject-connection", "ui-reject-corridor", "ui-reject-door-a", "ui-reject-door-b");
        var created = session.Apply(session.Snapshot.Revision, create);
        Assert.That(created.Success, Is.True, string.Join(Environment.NewLine, created.Diagnostics));
        var routeEdit = session.Apply(created.Value!.Revision,
            new SetCorridorRouteCommand(create.ConnectionId, Array.Empty<PointCm>()));
        Assert.That(routeEdit.Success, Is.True, string.Join(Environment.NewLine, routeEdit.Diagnostics));
        var authored = routeEdit.Value!.Document!;
        var originalBytes = codec.WriteCanonical(authored);
        var sourcePath = Path.Combine(temp.Path, "manual-route-rejection.dungeon.json");
        File.WriteAllBytes(sourcePath, originalBytes);

        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard });
        await viewModel.OpenPathAsync(sourcePath);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();
        viewModel.SelectedPassageId = create.ConnectionId;
        viewModel.MapTool = EditorMapTool.EditVertices;
        window.Canvas.FitToBounds();

        var movingDoor = authored.Doors.Single(door => door.RoomId == rooms[0].Id);
        var start = new PointCm((movingDoor.A.X + movingDoor.B.X) / 2, (movingDoor.A.Y + movingDoor.B.Y) / 2);
        var target = new PointCm(500, 4_000);
        var startPoint = CanvasPoint(window, viewModel.Scene!, start);
        var targetPoint = CanvasPoint(window, viewModel.Scene!, target);
        window.MouseDown(startPoint, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(targetPoint, RawInputModifiers.LeftMouseButton);
        Dispatcher.UIThread.RunJobs();

        var preview = window.Canvas.ActiveGeometryPreview;
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.IsBlocked, Is.True);
        Assert.That(preview.Message, Does.Contain("manually edited path").And.Contain("original passage is unchanged"));
        Assert.That(preview.Diagnostics.Select(item => item.Code), Does.Contain("route.manual-relocation"));
        window.MouseUp(targetPoint, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();

        Assert.That(codec.WriteCanonical(viewModel.Document!), Is.EqualTo(originalBytes),
            "A rejected manual-route drag must leave the passage and portal unchanged.");
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(viewModel.CanUndo, Is.False);
        Assert.That(viewModel.StatusIsError, Is.True);
        Assert.That(viewModel.StatusText, Does.Contain("manually edited path").And.Contain("original passage is unchanged"));
        Assert.That(viewModel.HasTechnicalDetails, Is.True);
        Assert.That(viewModel.TechnicalDetailsText, Does.Contain("route.manual-relocation")
            .And.Contain("No valid orthogonal endpoint connector"));
        Assert.That(window.StatusDetailsButton.IsVisible, Is.True);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task AboutDialog_UsesBoundedScrollableLayoutAcrossCommonLogicalDisplaySizes()
    {
        var ownerSizes = new[]
        {
            (Width: 731d, Height: 411d, Label: "small 720p logical work area"),
            (Width: 1097d, Height: 617d, Label: "1080p at 175 percent"),
            (Width: 1536d, Height: 864d, Label: "1080p at 125 percent")
        };

        foreach (var size in ownerSizes)
        {
            var owner = new Window { Width = size.Width, Height = size.Height };
            owner.Show();
            Dispatcher.UIThread.RunJobs();

            var dialog = MainWindow.CreateAboutDialog();
            var dialogTask = dialog.ShowDialog(owner);
            try
            {
                Dispatcher.UIThread.RunJobs();
                Assert.That(dialog.SizeToContent, Is.EqualTo(SizeToContent.Manual), size.Label);
                Assert.That(dialog.Width, Is.EqualTo(420), size.Label);
                Assert.That(dialog.Height, Is.EqualTo(240), size.Label);
                Assert.That(dialog.MinWidth, Is.EqualTo(dialog.MaxWidth), size.Label);
                Assert.That(dialog.MinHeight, Is.EqualTo(dialog.MaxHeight), size.Label);
                Assert.That(dialog.Bounds.Width, Is.LessThanOrEqualTo(owner.Bounds.Width), size.Label);
                Assert.That(dialog.Bounds.Height, Is.LessThanOrEqualTo(owner.Bounds.Height), size.Label);

                var layout = (Grid)dialog.Content!;
                var scroll = layout.Children.OfType<ScrollViewer>().Single();
                var footer = layout.Children.OfType<StackPanel>().Single();
                var close = footer.Children.OfType<Button>().Single();
                Assert.That(scroll.VerticalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Auto));
                Assert.That(scroll.HorizontalScrollBarVisibility, Is.EqualTo(ScrollBarVisibility.Disabled));
                Assert.That(scroll.Bounds.Height, Is.GreaterThan(0), "The information body must have a measured viewport.");
                Assert.That(footer.Bounds.Height, Is.GreaterThan(0), "The action row must remain measured and visible.");
                Assert.That(scroll.Bounds.Bottom, Is.LessThanOrEqualTo(footer.Bounds.Top),
                    "The scrollable body must end before the fixed action row.");

                var originalContent = scroll.Content;
                var originalWindowBounds = dialog.Bounds;
                var originalCloseBounds = BoundsInHost(dialog, close);
                scroll.Content = new TextBlock
                {
                    Text = string.Join(Environment.NewLine,
                        Enumerable.Repeat("Dungeon Studio information remains readable inside the bounded body.", 60)),
                    TextWrapping = TextWrapping.Wrap
                };
                Dispatcher.UIThread.RunJobs();
                Assert.That(scroll.Extent.Height, Is.GreaterThan(scroll.Viewport.Height),
                    "Long information must scroll inside the body rather than enlarge the window.");
                AssertWindowBoundsStable(dialog, originalWindowBounds, "Long content must not resize the About dialog.");
                AssertBoundsStable(dialog, close, originalCloseBounds, "Long content must not move the fixed Close action.");
                Assert.That(close.IsEffectivelyVisible, Is.True, "The Close action must remain reachable while the body scrolls.");

                scroll.Content = originalContent;
                Dispatcher.UIThread.RunJobs();
                AssertButtonBoundsStableAcrossInteractiveStates(dialog, close);
                await dialogTask;
                Assert.That(dialog.IsVisible, Is.False);
            }
            finally
            {
                if (dialog.IsVisible) dialog.Close();
                if (!dialogTask.IsCompleted) await dialogTask;
                owner.Close();
                Dispatcher.UIThread.RunJobs();
            }
        }
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task AboutDialog_PreservesEscapeAndDefaultEnterCloseBehavior()
    {
        var owner = new Window { Width = 731, Height = 411 };
        owner.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            foreach (var key in new[] { Key.Escape, Key.Enter })
            {
                var dialog = MainWindow.CreateAboutDialog();
                var dialogTask = dialog.ShowDialog(owner);
                Dispatcher.UIThread.RunJobs();
                dialog.KeyPress(key, RawInputModifiers.None, PhysicalKey.None, string.Empty);
                Dispatcher.UIThread.RunJobs();
                var closedByKey = !dialog.IsVisible;
                if (dialog.IsVisible) dialog.Close();
                await dialogTask;
                Assert.That(closedByKey, Is.True, $"{key} must close the About dialog.");
            }
        }
        finally
        {
            owner.Close();
            Dispatcher.UIThread.RunJobs();
        }
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task MainMenuShortcutsMiddlePanAndRejectedEdits_AreUsableInMemory()
    {
        var actionPrompt = new FakeEditorActionPrompt();
        var viewModel = TestSupport.CreateViewModel(prompt: new FakePrompt { Choice = ReplaceProjectChoice.Discard }, actionPrompt: actionPrompt);
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var topMenus = window.MainMenu.Items.OfType<MenuItem>().ToArray();
        Assert.That(topMenus.Select(item => item.Header?.ToString()),
            Is.EqualTo(new[] { "File", "Edit", "View", "Settings", "About Dungeon Studio" }));
        var fileMenu = topMenus[0];
        var editMenu = topMenus[1];
        Assert.That(fileMenu.Items.OfType<MenuItem>().Single(item => (item.Header?.ToString() ?? string.Empty).StartsWith("Save     ", StringComparison.Ordinal)).Command,
            Is.SameAs(viewModel.SaveCommand));
        Assert.That(editMenu.Items.OfType<MenuItem>().Single(item => item.Name == "DeleteSelectedRoomMenuItem").Command,
            Is.SameAs(viewModel.DeleteSelectedRoomCommand));
        Assert.That(editMenu.Items.OfType<MenuItem>().Single(item => item.Name == "DeleteSelectedPassageMenuItem").Command,
            Is.SameAs(viewModel.DeleteSelectedPassageCommand));
        Assert.That(((DockPanel)window.StatusBanner.Child!).Children, Does.Contain(window.StatusText));

        await ClickAsync(window, window.GenerateButton);
        var room = viewModel.Document!.Rooms.First(item => item.Role == RoomRole.Room);
        ClickMapRoom(window, viewModel.Scene!, room.Id);
        window.LabelBox.Text = "Shortcut room label";
        await ClickAsync(window, window.ApplyLabelButton);
        Assert.That(viewModel.CanUndo, Is.True);

        window.Canvas.Focus();
        window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo(room.DisplayLabel));
        window.KeyPress(Key.Z, RawInputModifiers.Control | RawInputModifiers.Shift, PhysicalKey.Z, "z");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("Shortcut room label"));

        window.LabelBox.Focus();
        window.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, "z");
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("Shortcut room label"),
            "Text editing shortcuts should not undo a document command.");
        window.Canvas.Focus();
        var beforeDelete = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        window.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, "Delete");
        await ((AsyncCommand)viewModel.DeleteSelectedRoomCommand).CurrentExecution;
        Assert.That(actionPrompt.Calls, Is.EqualTo(1), "Delete should invoke the room confirmation command.");
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeDelete));
        Assert.That(viewModel.StatusText, Does.Contain("canceled"));

        var scene = viewModel.Scene!;
        var fill = scene.Fills.Single(item => !item.IsCorridor && item.OwnerId == room.Id);
        var center = new PointCm((int)fill.Points.Average(point => point.X), (int)fill.Points.Average(point => point.Y));
        var centerScreen = CanvasPoint(window, scene, center);
        var beforeViewNavigation = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!);
        var offsetBeforePan = window.Canvas.ViewOffset;
        var scaleBeforeZoom = window.Canvas.ZoomScale;
        var emptyPoint = window.Canvas.TranslatePoint(new Point(8, 8), window);
        var emptyDragEnd = window.Canvas.TranslatePoint(new Point(44, 32), window);
        Assert.That(emptyPoint, Is.Not.Null);
        Assert.That(emptyDragEnd, Is.Not.Null);
        window.MouseDown(emptyPoint!.Value, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(emptyDragEnd!.Value, RawInputModifiers.LeftMouseButton);
        window.MouseUp(emptyDragEnd.Value, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.ViewOffset, Is.EqualTo(offsetBeforePan), "Left drag on empty canvas must never pan.");
        Assert.That(window.Canvas.HasActiveGesture, Is.False, "An empty-space left drag must release its pointer capture.");

        window.MouseDown(centerScreen, MouseButton.Middle, RawInputModifiers.None);
        var panDelta = new Vector(48, 32);
        var panEnd = centerScreen + panDelta;
        window.MouseMove(panEnd, RawInputModifiers.MiddleMouseButton);
        window.MouseUp(panEnd, MouseButton.Middle, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.ViewOffset, Is.Not.EqualTo(offsetBeforePan), "Middle drag must pan the viewport.");
        Assert.That(window.Canvas.HasActiveGesture, Is.False, "Pointer release must end panning capture.");
        window.MouseDown(panEnd, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(panEnd, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.SelectedRoomId, Is.EqualTo(room.Id), "The middle drag should move the map under the pointer.");
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeViewNavigation),
            "Panning changes only the view and must not mutate project geometry.");
        window.MouseWheel(panEnd, new Vector(0, 1), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.Canvas.ZoomScale, Is.GreaterThan(scaleBeforeZoom), "Mouse wheel must zoom the viewport.");
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeViewNavigation),
            "Zooming changes only the view and must not mutate project geometry.");

        viewModel.SelectedPassageId = viewModel.Document!.Connections.OrderBy(item => item.Id, StringComparer.Ordinal).First().Id;
        Assert.That(viewModel.CanEditSelectedPassage, Is.True, "The explicitly selected passage must route this edit to a real passage command.");
        Assert.That(viewModel.SelectedPassageId, Is.Not.Null, "A passage must be selected before editing its corridor geometry.");
        var beforeInvalidEdit = new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document);
        var wasDirtyBeforeRejectedEdit = viewModel.IsDirty;
        var couldUndoBeforeRejectedEdit = viewModel.CanUndo;
        var couldRedoBeforeRejectedEdit = viewModel.CanRedo;
        // This is syntactically valid geometry, but a triangle is invalid for the passage's physical contract.
        // It must reach the shared editor command and validator rather than fail in text parsing.
        viewModel.PassageCorridorVertices = "100000,100000; 100500,100000; 100000,100500";
        Assert.That(window.ApplyPassageGeometryButton.Command, Is.SameAs(viewModel.ApplyPassageGeometryCommand));
        viewModel.ApplyPassageGeometryCommand.Execute(null);
        Dispatcher.UIThread.RunJobs();
        Assert.That(viewModel.StatusIsError, Is.True,
            $"A rejected geometry command must set the error status. Status: {viewModel.StatusText}");
        Assert.That(viewModel.StatusText, Does.Contain("The edit was rejected; the document is unchanged."));
        Assert.That(viewModel.StatusText, Does.Contain("doorway"));
        Assert.That(viewModel.StatusText, Does.Not.Contain("door.boundary"), "The status banner should use a concise user-facing explanation.");
        Assert.That(viewModel.HasTechnicalDetails, Is.True);
        Assert.That(window.StatusDetailsButton.IsVisible, Is.True);
        Assert.That(viewModel.StatusDiagnostics.Select(item => item.Code), Does.Contain("door.boundary"),
            "The original Core diagnostic code remains available separately.");
        Assert.That(viewModel.TechnicalDetailsText, Does.Contain("door.boundary"));
        var detailsDialog = MainWindow.CreateDiagnosticDetailsDialog(viewModel.TechnicalDetailsText);
        Assert.That(((DockPanel)detailsDialog.Content!).Children.OfType<TextBox>().Single().Text, Does.Contain("door.boundary"));
        Assert.That(((SolidColorBrush)window.StatusBanner.Background!).Color, Is.EqualTo(Color.Parse("#F7E3DE")));
        Assert.That(new Dungeon.ProjectFiles.ProjectJsonCodec().WriteCanonical(viewModel.Document!), Is.EqualTo(beforeInvalidEdit));
        Assert.That(viewModel.IsDirty, Is.EqualTo(wasDirtyBeforeRejectedEdit), "Rejected edits must not change dirty state.");
        Assert.That(viewModel.CanUndo, Is.EqualTo(couldUndoBeforeRejectedEdit), "Rejected edits must not add an Undo entry.");
        Assert.That(viewModel.CanRedo, Is.EqualTo(couldRedoBeforeRejectedEdit), "Rejected edits must not change Redo state.");

        var aboutDialog = MainWindow.CreateAboutDialog();
        var aboutTask = aboutDialog.ShowDialog(window);
        Dispatcher.UIThread.RunJobs();
        var aboutClose = ((Grid)aboutDialog.Content!).Children.OfType<StackPanel>()
            .SelectMany(panel => panel.Children.OfType<Button>()).Single();
        AssertButtonBoundsStableAcrossInteractiveStates(aboutDialog, aboutClose);
        await aboutTask;

        var deleteDialog = AvaloniaEditorActionPrompt.CreateDeleteRoomDialog("Room 1", 2);
        var deleteTask = deleteDialog.ShowForAsync(window);
        Dispatcher.UIThread.RunJobs();
        AssertButtonBoundsStableAcrossInteractiveStates(deleteDialog, deleteDialog.ChoiceButtons[1]);
        Assert.That(await deleteTask, Is.True);

        var keyboardDeleteDialog = AvaloniaEditorActionPrompt.CreateDeleteRoomDialog("Room 1", 0);
        var keyboardDeleteResult = keyboardDeleteDialog.ShowForAsync(window);
        Dispatcher.UIThread.RunJobs();
        Assert.That(keyboardDeleteDialog.ChoiceButtons[0].IsFocused, Is.True,
            "Opening the real delete prompt must establish focus on its initial Cancel option.");
        keyboardDeleteDialog.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(keyboardDeleteDialog.SelectedIndex, Is.EqualTo(1));
        Assert.That(keyboardDeleteDialog.ChoiceButtons[1].IsFocused, Is.True,
            "Arrow navigation must move real keyboard focus to Delete.");
        Assert.That(((SolidColorBrush)keyboardDeleteDialog.SelectionBorders[1].BorderBrush!).Color,
            Is.EqualTo(Color.Parse(UiTheme.FocusAccent)));
        keyboardDeleteDialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Assert.That(await keyboardDeleteResult, Is.True, "Enter must confirm the newly selected Delete action.");

        var disabledChoiceDialog = new KeyboardChoiceDialog<string>("Test", "Choose", new[]
        {
            ("Cancel", "cancel"), ("Unavailable", "invalid"), ("Continue", "continue")
        }, cancelIndex: 0, enabled: new[] { true, false, true });
        var disabledChoiceResult = disabledChoiceDialog.ShowForAsync(window);
        Dispatcher.UIThread.RunJobs();
        disabledChoiceDialog.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Assert.That(disabledChoiceDialog.SelectedIndex, Is.EqualTo(2), "Arrow navigation must skip disabled choices.");
        disabledChoiceDialog.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Assert.That(disabledChoiceDialog.SelectedIndex, Is.EqualTo(0), "Disabled choices cannot become selected.");
        disabledChoiceDialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Assert.That(await disabledChoiceResult, Is.EqualTo("cancel"));

        var cancelDialog = AvaloniaEditorActionPrompt.CreateDeleteRoomDialog("Room 1", 0);
        var cancelResult = cancelDialog.ShowForAsync(window);
        Dispatcher.UIThread.RunJobs();
        cancelDialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Assert.That(await cancelResult, Is.False);

        var closeDialog = new KeyboardChoiceDialog<ReplaceProjectChoice?>("Unsaved project", "Choose", new[]
        {
            ("Save", (ReplaceProjectChoice?)ReplaceProjectChoice.Save),
            ("Discard", ReplaceProjectChoice.Discard),
            ("Cancel", ReplaceProjectChoice.Cancel)
        }, cancelIndex: 2, initialIndex: 2);
        var closeResult = closeDialog.ShowForAsync(window);
        Dispatcher.UIThread.RunJobs();
        closeDialog.Close(); // Mirrors closing the native window from its title bar.
        Assert.That(await closeResult, Is.Null);

        window.Close();
        Dispatcher.UIThread.RunJobs();
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task UnsavedSaveDiscardAndCancelButtonsKeepDialogLayoutStableAcrossRealInputStates()
    {
        var owner = new Window { Width = 800, Height = 600 };
        owner.Show();
        Dispatcher.UIThread.RunJobs();
        var expected = new[] { ReplaceProjectChoice.Save, ReplaceProjectChoice.Discard, ReplaceProjectChoice.Cancel };

        var tabDialog = AvaloniaUnsavedChangesPrompt.CreateUnsavedChangesDialog(initialIndex: 2);
        var tabResult = tabDialog.ShowForAsync(owner);
        Dispatcher.UIThread.RunJobs();
        var tabLayout = CaptureChoiceLayout(tabDialog);
        Assert.That(tabDialog.ChoiceButtons[2].IsFocused, Is.True, "Opening the production prompt must focus its Cancel action.");
        foreach (var expectedIndex in new[] { 0, 1, 2, 0 })
        {
            tabDialog.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.None, string.Empty);
            Dispatcher.UIThread.RunJobs();
            Assert.That(tabDialog.SelectedIndex, Is.EqualTo(expectedIndex), "Tab must move focus through the real dialog actions.");
            Assert.That(tabDialog.ChoiceButtons.Count(button => button.IsFocused), Is.EqualTo(1));
            Assert.That(tabDialog.ChoiceButtons[expectedIndex].IsFocused, Is.True);
            AssertChoiceLayoutStable(tabDialog, tabLayout, $"Tab focus on choice {expectedIndex}");
        }
        foreach (var expectedIndex in new[] { 2, 1, 0 })
        {
            tabDialog.KeyPress(Key.Tab, RawInputModifiers.Shift, PhysicalKey.None, string.Empty);
            Dispatcher.UIThread.RunJobs();
            Assert.That(tabDialog.SelectedIndex, Is.EqualTo(expectedIndex), "Shift+Tab must move focus backward through the real dialog actions.");
            Assert.That(tabDialog.ChoiceButtons.Count(button => button.IsFocused), Is.EqualTo(1));
            Assert.That(tabDialog.ChoiceButtons[expectedIndex].IsFocused, Is.True);
            AssertChoiceLayoutStable(tabDialog, tabLayout, $"Shift+Tab focus on choice {expectedIndex}");
        }
        tabDialog.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Assert.That(await tabResult, Is.EqualTo(ReplaceProjectChoice.Cancel));

        var keyboardDialog = AvaloniaUnsavedChangesPrompt.CreateUnsavedChangesDialog(initialIndex: 2);
        var keyboardResult = keyboardDialog.ShowForAsync(owner);
        Dispatcher.UIThread.RunJobs();
        var keyboardLayout = CaptureChoiceLayout(keyboardDialog);
        keyboardDialog.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(keyboardDialog.SelectedIndex, Is.EqualTo(1));
        AssertChoiceLayoutStable(keyboardDialog, keyboardLayout, "Selecting Discard");
        keyboardDialog.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(keyboardDialog.SelectedIndex, Is.EqualTo(0));
        AssertChoiceLayoutStable(keyboardDialog, keyboardLayout, "Selecting Save");
        keyboardDialog.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(keyboardDialog.SelectedIndex, Is.EqualTo(1));
        AssertChoiceLayoutStable(keyboardDialog, keyboardLayout, "Returning to Discard");
        keyboardDialog.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.None, string.Empty);
        Dispatcher.UIThread.RunJobs();
        Assert.That(await keyboardResult, Is.EqualTo(ReplaceProjectChoice.Discard));

        foreach (var choice in expected)
        {
            var dialog = AvaloniaUnsavedChangesPrompt.CreateUnsavedChangesDialog((int)choice);
            var result = dialog.ShowForAsync(owner);
            Dispatcher.UIThread.RunJobs();
            foreach (var button in dialog.ChoiceButtons)
                AssertButtonHoverAndFocusKeepWindowStable(dialog, button);

            var selected = dialog.ChoiceButtons[(int)choice];
            var point = selected.TranslatePoint(new Point(selected.Bounds.Width / 2, selected.Bounds.Height / 2), dialog);
            Assert.That(point, Is.Not.Null);
            var layout = CaptureChoiceLayout(dialog);
            dialog.MouseMove(point!.Value, RawInputModifiers.None);
            dialog.MouseDown(point.Value, MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.That(selected.IsPressed, Is.True, $"{choice} button should enter its pressed state.");
            AssertChoiceLayoutStable(dialog, layout, $"{choice} pressed state");
            dialog.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            AssertChoiceLayoutStable(dialog, layout, $"{choice} activation before close");
            Assert.That(await result, Is.EqualTo(choice));
        }

        var closingDialog = AvaloniaUnsavedChangesPrompt.CreateUnsavedChangesDialog();
        var closingResult = closingDialog.ShowForAsync(owner);
        Dispatcher.UIThread.RunJobs();
        var closingBounds = closingDialog.Bounds;
        closingDialog.Close();
        Dispatcher.UIThread.RunJobs();
        AssertWindowBoundsStable(closingDialog, closingBounds, "Title-bar close must not resize the confirmation dialog.");
        Assert.That(await closingResult, Is.Null, "Closing the dialog remains a cancellation.");
        owner.Close();
    }

    private static void DragMap(MainWindow window, Point start, Point end)
    {
        window.MouseDown(start, MouseButton.Left, RawInputModifiers.None);
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseUp(end, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static Point CanvasPoint(MainWindow window, MapScene scene, PointCm point)
    {
        var local = window.Canvas.WorldToCanvasPoint(point);
        var result = window.Canvas.TranslatePoint(local, window);
        Assert.That(result, Is.Not.Null);
        return result!.Value;
    }

    private static Point CanvasPoint(MainWindow window, MapScene scene, PointHalfCm point)
    {
        var local = window.Canvas.WorldToCanvasPoint(point);
        var result = window.Canvas.TranslatePoint(local, window);
        Assert.That(result, Is.Not.Null);
        return result!.Value;
    }

    private static async Task ClickAsync(MainWindow window, Button button)
    {
        button.BringIntoView();
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsEffectivelyEnabled, Is.True, "Cannot click a disabled button.");
        var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window);
        Assert.That(point, Is.Not.Null);
        window.MouseDown(point!.Value, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
        if (button.Command is AsyncCommand command)
            await command.CurrentExecution;
        Dispatcher.UIThread.RunJobs();
    }

    private static MenuItem FindMenuItem(MainWindow window, string topMenu, string itemHeaderPrefix) =>
        window.MainMenu.Items.OfType<MenuItem>().Single(item => item.Header?.ToString() == topMenu)
            .Items.OfType<MenuItem>().Single(item => (item.Header?.ToString() ?? string.Empty).StartsWith(itemHeaderPrefix, StringComparison.Ordinal));

    private static void AssertButtonBoundsStableAcrossInteractiveStates(Window host, Button button)
    {
        Dispatcher.UIThread.RunJobs();
        var originalBounds = BoundsInHost(host, button);
        var originalHostBounds = host.Bounds;
        Assert.That(originalBounds.Width, Is.GreaterThan(0));
        var center = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), host);
        Assert.That(center, Is.Not.Null);
        var point = center!.Value;

        host.MouseMove(point, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsPointerOver, Is.True, "The headless pointer must actually enter the production button.");
        AssertBoundsStable(host, button, originalBounds, "Hover must not change button bounds or position.");
        AssertWindowBoundsStable(host, originalHostBounds, "Hover must not change dialog bounds.");

        button.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsFocused, Is.True);
        AssertBoundsStable(host, button, originalBounds, "Focus must not change button bounds or position.");
        AssertWindowBoundsStable(host, originalHostBounds, "Focus must not change dialog bounds.");

        host.MouseMove(new Point(0, 0), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsPointerOver, Is.False, "The headless pointer must leave the open dialog button.");
        AssertBoundsStable(host, button, originalBounds, "Pointer exit must not change button bounds or position.");
        AssertWindowBoundsStable(host, originalHostBounds, "Pointer exit must not change dialog bounds.");

        host.MouseMove(point, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsPointerOver, Is.True, "The headless pointer must re-enter the production button.");
        AssertBoundsStable(host, button, originalBounds, "Pointer re-entry must not change button bounds or position.");
        AssertWindowBoundsStable(host, originalHostBounds, "Pointer re-entry must not change dialog bounds.");

        host.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsPressed, Is.True, "The real production button must enter its pressed state on pointer down.");
        AssertBoundsStable(host, button, originalBounds, "Pressed state must not change button bounds or position.");
        AssertWindowBoundsStable(host, originalHostBounds, "Pressed state must not change dialog bounds.");
        host.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void AssertButtonHoverAndFocusKeepWindowStable(
        KeyboardChoiceDialog<ReplaceProjectChoice?> host, Button button)
    {
        Dispatcher.UIThread.RunJobs();
        var layout = CaptureChoiceLayout(host);
        var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), host);
        Assert.That(point, Is.Not.Null);
        host.MouseMove(point!.Value, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsPointerOver, Is.True, "Pointer input must enter each actual unsaved-project option.");
        AssertChoiceLayoutStable(host, layout, "Hover");
        button.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsFocused, Is.True, "Keyboard focus must reach each actual unsaved-project option.");
        AssertChoiceLayoutStable(host, layout, "Programmatic focus");
        host.MouseMove(new Point(0, 0), RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.That(button.IsPointerOver, Is.False, "Pointer exit must leave each actual unsaved-project option.");
        AssertChoiceLayoutStable(host, layout, "Pointer exit");
    }

    private static void AssertWindowBoundsStable(Window window, Rect expected, string message)
    {
        Assert.That(window.Bounds.X, Is.EqualTo(expected.X).Within(0.1), message + " X position.");
        Assert.That(window.Bounds.Y, Is.EqualTo(expected.Y).Within(0.1), message + " Y position.");
        Assert.That(window.Bounds.Width, Is.EqualTo(expected.Width).Within(0.1), message + " width.");
        Assert.That(window.Bounds.Height, Is.EqualTo(expected.Height).Within(0.1), message + " height.");
    }

    private sealed record ChoiceDialogLayout(
        Rect Window, Rect Content, Rect Message, Rect Choices,
        IReadOnlyList<Rect> Borders, IReadOnlyList<Rect> Buttons);

    private static ChoiceDialogLayout CaptureChoiceLayout(KeyboardChoiceDialog<ReplaceProjectChoice?> dialog) =>
        new(dialog.Bounds,
            BoundsInHost(dialog, dialog.ContentPanel),
            BoundsInHost(dialog, dialog.MessageText),
            BoundsInHost(dialog, dialog.ChoicePanel),
            dialog.SelectionBorders.Select(border => BoundsInHost(dialog, border)).ToArray(),
            dialog.ChoiceButtons.Select(button => BoundsInHost(dialog, button)).ToArray());

    private static void AssertChoiceLayoutStable(KeyboardChoiceDialog<ReplaceProjectChoice?> dialog,
        ChoiceDialogLayout expected, string message)
    {
        AssertWindowBoundsStable(dialog, expected.Window, message + " must preserve window bounds.");
        AssertBoundsStable(dialog, dialog.ContentPanel, expected.Content, message + " must preserve content bounds.");
        AssertBoundsStable(dialog, dialog.MessageText, expected.Message, message + " must preserve message bounds.");
        AssertBoundsStable(dialog, dialog.ChoicePanel, expected.Choices, message + " must preserve the choice-row bounds.");
        for (var index = 0; index < dialog.ChoiceButtons.Count; index++)
        {
            AssertBoundsStable(dialog, dialog.SelectionBorders[index], expected.Borders[index],
                message + $" must preserve choice border {index} bounds.");
            AssertBoundsStable(dialog, dialog.ChoiceButtons[index], expected.Buttons[index],
                message + $" must preserve button {index} bounds.");
        }
    }

    private static void AssertBoundsStable(Window host, Control control, Rect expected, string message)
    {
        var actual = BoundsInHost(host, control);
        Assert.That(actual.X, Is.EqualTo(expected.X).Within(0.1), message + " X position.");
        Assert.That(actual.Y, Is.EqualTo(expected.Y).Within(0.1), message + " Y position.");
        Assert.That(actual.Width, Is.EqualTo(expected.Width).Within(0.1), message + " width.");
        Assert.That(actual.Height, Is.EqualTo(expected.Height).Within(0.1), message + " height.");
    }

    private static Rect BoundsInHost(Window host, Control control)
    {
        var corners = new[]
        {
            new Point(0, 0),
            new Point(control.Bounds.Width, 0),
            new Point(control.Bounds.Width, control.Bounds.Height),
            new Point(0, control.Bounds.Height)
        }.Select(point => control.TranslatePoint(point, host)).ToArray();
        Assert.That(corners, Has.None.Null);
        var points = corners.Select(point => point!.Value).ToArray();
        var left = points.Min(point => point.X);
        var top = points.Min(point => point.Y);
        var right = points.Max(point => point.X);
        var bottom = points.Max(point => point.Y);
        return new Rect(left, top, right - left, bottom - top);
    }

    private static void ClickMapRoom(MainWindow window, MapScene scene, string roomId)
    {
        var fill = scene.Fills.Single(item => !item.IsCorridor && item.OwnerId == roomId);
        var worldX = fill.Points.Average(point => (double)point.X);
        var worldY = fill.Points.Average(point => (double)point.Y);
        var width = window.Canvas.Bounds.Width;
        var height = window.Canvas.Bounds.Height;
        var centerX = ((double)scene.MinX + scene.MaxX) / 2;
        var centerY = ((double)scene.MinY + scene.MaxY) / 2;
        var scale = Math.Clamp(Math.Min((width - 96) / Math.Max(1, scene.MaxX - scene.MinX),
            (height - 96) / Math.Max(1, scene.MaxY - scene.MinY)), 0.002, 0.5);
        var localPoint = new Point(width / 2 + (worldX - centerX) * scale, height / 2 - (worldY - centerY) * scale);
        var point = window.Canvas.TranslatePoint(localPoint, window);
        Assert.That(point, Is.Not.Null);
        window.MouseDown(point!.Value, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static PointCm CenterlineClickPoint(DungeonDocument document, ConnectionModel connection)
    {
        var corridor = document.Corridors.Single(item => item.ConnectionId == connection.Id);
        if (corridor.Route.Mode == CorridorRouteMode.Spline)
        {
            var span = corridor.Route.SplineSegments.OrderByDescending(segment =>
                    Math.Abs((long)segment.End.X2 - segment.Start.X2)
                    + Math.Abs((long)segment.End.Y2 - segment.Start.Y2))
                .First();
            const double t = 0.5;
            var inverse = 1 - t;
            var x2 = inverse * inverse * inverse * span.Start.X2
                + 3 * inverse * inverse * t * span.Control1.X2
                + 3 * inverse * t * t * span.Control2.X2
                + t * t * t * span.End.X2;
            var y2 = inverse * inverse * inverse * span.Start.Y2
                + 3 * inverse * inverse * t * span.Control1.Y2
                + 3 * inverse * t * t * span.Control2.Y2
                + t * t * t * span.End.Y2;
            return new PointCm(checked((int)Math.Round(x2 / 2, MidpointRounding.AwayFromZero)),
                checked((int)Math.Round(y2 / 2, MidpointRounding.AwayFromZero)));
        }

        Assert.That(CorridorRouteGeometry.TryGetCenterLine(document, connection, out var centerline), Is.True);
        var longest = Enumerable.Range(0, centerline.Count - 1)
            .Select(index => (A: centerline[index], B: centerline[index + 1],
                Length: Math.Abs((long)centerline[index + 1].X - centerline[index].X)
                    + Math.Abs((long)centerline[index + 1].Y - centerline[index].Y)))
            .OrderByDescending(segment => segment.Length).First();
        return new PointCm((longest.A.X + longest.B.X) / 2, (longest.A.Y + longest.B.Y) / 2);
    }

    private static void ClickMapWorldPoint(MainWindow window, PointCm world)
    {
        var localPoint = window.Canvas.WorldToCanvasPoint(world);
        var point = window.Canvas.TranslatePoint(localPoint, window);
        Assert.That(point, Is.Not.Null);
        window.MouseDown(point!.Value, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(point.Value, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }
}
