using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using WorldAtlas.Desktop;
using WorldAtlas.Desktop.Controls;
using WorldAtlas.Desktop.Dungeon;
using WorldAtlas.Desktop.ViewModels;
using WorldAtlas.Observations.Models;
using WorldAtlas.Observations.Navigation;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class DungeonViewerInteractionTests
{
    private static string FixtureDirectory =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "atlas-c");

    [AvaloniaTest]
    public void DungeonCanvasAndKeyboardListShareSelectionWhileWorldStateSurvivesOverlayAndReturn()
    {
        var demoDirectory = Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo");
        var world = MainWindowViewModel.LoadBundledDemo(demoDirectory);
        world.SelectMapHex("hex-2");
        var window = new MainWindow(world) { Width = 1280, Height = 800 };
        window.Show();
        window.UpdateLayout();

        var map = window.FindControl<HexMapView>("MapView")!;
        map.ZoomFromCenter(1.3d);
        var mapZoom = map.Zoom;
        var mapPan = map.Pan;
        var selectedWorldEntity = world.SelectedEntityIdentity;
        var observationComparison = world.ComparisonHeadline;
        var beforeObservation = world.BeforeChoice.Observation.RawDigest;
        var afterObservation = world.AfterChoice.Observation.RawDigest;
        var worldFocus = window.FindControl<Button>("OpenDungeonButton")!;
        worldFocus.Focus();

        var snapshot = new DungeonDocumentReader().ReadBytes(
            File.ReadAllBytes(Path.Combine(FixtureDirectory, "golden-42.dungeon.json")));
        window.ShowDungeonSnapshot(snapshot, worldFocus);
        window.UpdateLayout();

        var worldContent = window.FindControl<Grid>("WorldContent")!;
        var pane = window.FindControl<Border>("DungeonPane")!;
        var canvas = window.FindControl<DungeonSceneView>("DungeonCanvas")!;
        var list = window.FindControl<ListBox>("DungeonSelectionList")!;
        Assert.That(pane.IsVisible, Is.True);
        Assert.That(worldContent.IsEnabled, Is.False);
        Assert.That(map.SuppressAutoFit, Is.True);
        Assert.That(canvas.Scale, Is.GreaterThan(0d));
        Assert.That(canvas.Camera.YDirection, Is.EqualTo(Simulation.Ui.Viewport.ViewportYDirection.Up));
        Assert.That(canvas.Camera.LocalOrigin.X, Is.EqualTo(snapshot.VisibleBounds.CenterX));
        Assert.That(canvas.Camera.LocalOrigin.Y, Is.EqualTo(snapshot.VisibleBounds.CenterY));
        var paneViewModel = (DungeonPaneViewModel)pane.DataContext!;
        Assert.That(paneViewModel.ProjectId, Is.EqualTo(snapshot.Document.ProjectId));
        Assert.That(paneViewModel.SchemaProfile, Does.Contain($"Schema {snapshot.Document.SchemaVersion}"));
        Assert.That(paneViewModel.DocumentState, Is.EqualTo("Validated"));
        Assert.That(paneViewModel.FloorSummary, Does.Contain("elevation 0 cm"));
        Assert.That(paneViewModel.OriginSummary, Does.Contain("seed 42"));

        var projected = canvas.ProjectLocalPoint(0d, 0d);
        Assert.That(canvas.TryUnproject(projected, out var unprojected), Is.True);
        Assert.That(unprojected.X, Is.EqualTo(0d).Within(1e-6));
        Assert.That(unprojected.Y, Is.EqualTo(0d).Within(1e-6));
        var windowPoint = canvas.TranslatePoint(projected, window)
            ?? throw new InvalidOperationException("Dungeon room point could not be translated.");
        window.MouseDown(windowPoint, MouseButton.Left);
        window.MouseUp(windowPoint, MouseButton.Left);

        var entryRoomId = snapshot.Document.EntryRoomId;
        Assert.That(canvas.SelectedElement, Is.EqualTo(new DungeonElementKey(
            snapshot.CanonicalDigest, DungeonElementKind.Room, entryRoomId)));
        Assert.That(list.SelectedItem, Is.EqualTo(list.Items.Cast<DungeonSelectionItem>().Single(item => item.Key.ElementId == entryRoomId)));
        var paneFacts = paneViewModel.InspectorFacts;
        Assert.That(paneFacts.Single(fact => fact.Name == "Room ID").DisplayValue, Is.EqualTo(entryRoomId));
        Assert.That(paneFacts.Single(fact => fact.Name == "Role").DisplayValue, Is.EqualTo("Entry"));

        list.Focus();
        var nextIndex = list.SelectedIndex + 1 < list.Items.Count ? list.SelectedIndex + 1 : list.SelectedIndex - 1;
        window.KeyPress(nextIndex > list.SelectedIndex ? Key.Down : Key.Up, RawInputModifiers.None,
            nextIndex > list.SelectedIndex ? PhysicalKey.ArrowDown : PhysicalKey.ArrowUp, null);
        Assert.That(canvas.SelectedElement, Is.EqualTo(paneViewModel.SelectedItem!.Key));

        var passage = snapshot.SelectionItems.First(item => item.Key.Kind == DungeonElementKind.Passage);
        list.SelectedItem = passage;
        window.UpdateLayout();
        Assert.That(canvas.SelectedElement, Is.EqualTo(passage.Key));
        Assert.That(paneViewModel.InspectorFacts
            .Any(fact => fact.Name == "Connection ID" && fact.DisplayValue == passage.Key.ElementId), Is.True);
        var corridorId = snapshot.Document.Corridors.Single(corridor => corridor.ConnectionId == passage.Key.ElementId).Id;
        Assert.That(paneViewModel.InspectorFacts.Any(fact => fact.Name == "Corridor ID" && fact.DisplayValue == corridorId), Is.True);
        Assert.That(paneViewModel.InspectorFacts.Any(fact => fact.Name.StartsWith("Door segment", StringComparison.Ordinal)), Is.True);

        window.Width = 1400;
        window.UpdateLayout();
        Assert.That(map.Zoom, Is.EqualTo(mapZoom));
        Assert.That(map.Pan, Is.EqualTo(mapPan));

        window.FindControl<Button>("ReturnToWorldButton")!.RaiseEvent(
            new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Assert.That(pane.IsVisible, Is.False);
        Assert.That(worldContent.IsEnabled, Is.True);
        Assert.That(map.SuppressAutoFit, Is.False);
        Assert.That(map.Zoom, Is.EqualTo(mapZoom));
        Assert.That(map.Pan, Is.EqualTo(mapPan));
        Assert.That(world.SelectedEntityIdentity, Is.EqualTo(selectedWorldEntity));
        Assert.That(world.ComparisonHeadline, Is.EqualTo(observationComparison));
        Assert.That(world.BeforeChoice.Observation.RawDigest, Is.EqualTo(beforeObservation));
        Assert.That(world.AfterChoice.Observation.RawDigest, Is.EqualTo(afterObservation));
        Assert.That(Avalonia.Controls.TopLevel.GetTopLevel(window)?.FocusManager?.GetFocusedElement(), Is.SameAs(worldFocus));
    }

    [AvaloniaTest]
    public void OpeningAnotherSnapshotReplacesTheDungeonSelectionRevisionOnlyAfterItIsReady()
    {
        var world = MainWindowViewModel.LoadBundledDemo(Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo"));
        var window = new MainWindow(world) { Width = 1280, Height = 800 };
        window.Show();
        window.UpdateLayout();
        var reader = new DungeonDocumentReader();
        var pane = window.FindControl<Border>("DungeonPane")!;
        var canvas = window.FindControl<DungeonSceneView>("DungeonCanvas")!;

        var first = reader.ReadBytes(File.ReadAllBytes(Path.Combine(FixtureDirectory, "golden-42.dungeon.json")));
        window.ShowDungeonSnapshot(first);
        var oldSelection = first.SelectionItems[0];
        window.FindControl<ListBox>("DungeonSelectionList")!.SelectedItem = oldSelection;
        Assert.That(canvas.SelectedElement, Is.EqualTo(oldSelection.Key));

        var draft = File.ReadAllBytes(Path.Combine(FixtureDirectory, "conforming-draft.dungeon.json"));
        Assert.Throws<DungeonViewerOpenException>(() => reader.ReadBytes(draft));
        Assert.That(((DungeonPaneViewModel)pane.DataContext!).Snapshot, Is.SameAs(first));
        Assert.That(canvas.Snapshot, Is.SameAs(first));
        Assert.That(canvas.SelectedElement, Is.EqualTo(oldSelection.Key));

        var second = reader.ReadBytes(File.ReadAllBytes(Path.Combine(FixtureDirectory, "spline-schema5.dungeon.json")));
        window.ShowDungeonSnapshot(second);
        Assert.That(((DungeonPaneViewModel)pane.DataContext!).Snapshot, Is.SameAs(second));
        Assert.That(canvas.Snapshot, Is.SameAs(second));
        Assert.That(canvas.SelectedElement, Is.Null);
    }
}
