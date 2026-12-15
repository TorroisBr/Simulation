using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using City.Core;
using WorldAtlas.Desktop;
using WorldAtlas.Desktop.City;
using WorldAtlas.Desktop.Controls;
using WorldAtlas.Desktop.Dungeon;
using WorldAtlas.Desktop.ViewModels;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class CityViewerInteractionTests
{
    private static string CityFixture(string name) =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "city", name);

    private static string DungeonFixture(string name) =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "atlas-c", name);

    [AvaloniaTest]
    public void CitySelectionCameraAndWorldFocusSurviveCityDungeonReplacementAndReturn()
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
        var worldSelection = world.SelectedEntityIdentity;
        var comparison = world.ComparisonHeadline;
        var worldFocus = window.FindControl<Button>("OpenCityButton")!;
        worldFocus.Focus();

        var city = new CityDocumentReader().ReadBytes(File.ReadAllBytes(CityFixture("seed-0.city.json")));
        window.ShowCitySnapshot(city, worldFocus);
        window.UpdateLayout();

        var cityPane = window.FindControl<Border>("CityPane")!;
        var dungeonPane = window.FindControl<Border>("DungeonPane")!;
        var canvas = window.FindControl<CitySceneView>("CityCanvas")!;
        var list = window.FindControl<ListBox>("CitySelectionList")!;
        var cityVm = (CityPaneViewModel)cityPane.DataContext!;
        Assert.That(cityPane.IsVisible, Is.True);
        Assert.That(dungeonPane.IsVisible, Is.False);
        Assert.That(window.FindControl<Grid>("WorldContent")!.IsEnabled, Is.False);
        Assert.That(map.SuppressAutoFit, Is.True);
        Assert.That(canvas.Bounds.Width, Is.GreaterThan(0d));
        Assert.That(canvas.Camera.YDirection, Is.EqualTo(Simulation.Ui.Viewport.ViewportYDirection.Up));
        Assert.That(canvas.Camera.LocalOrigin, Is.EqualTo(new Simulation.Ui.Viewport.ViewportPoint(7_700, 6_700)));
        Assert.That(cityVm.DocumentTitle, Is.EqualTo("Standalone City document"));
        Assert.That(cityVm.InspectorFacts.Single(fact => fact.Name == "Schema").Value, Is.EqualTo("1"));
        Assert.That(cityVm.InspectorFacts.Single(fact => fact.Name == "Seed").Value, Is.EqualTo("0"));
        Assert.That(cityVm.InspectorFacts.Single(fact => fact.Name == "Recorded rules").Value,
            Is.EqualTo(CityContract.RulesId));

        canvas.ZoomFromCenter(1.12d);
        Assert.That(canvas.Scale, Is.GreaterThan(0d));
        Assert.That(canvas.FitToView(), Is.True);
        var building = city.SelectionItems.Single(item => item.Key.Kind == CityElementKind.Building && item.Key.Id == "f-0-0-0-0");
        list.SelectedItem = building;
        window.UpdateLayout();
        Assert.That(canvas.SelectedElement, Is.EqualTo(building.Key));
        Assert.That(cityVm.InspectorFacts.Single(fact => fact.Name == "Lot").Value, Is.EqualTo("l-0-0-0-0"));

        var buildingCenter = canvas.ProjectLocalPoint(2_794, 2_172);
        var buildingWindowPoint = canvas.TranslatePoint(buildingCenter, window)
            ?? throw new InvalidOperationException("City footprint center could not be translated.");
        window.MouseDown(buildingWindowPoint, MouseButton.Left);
        window.MouseUp(buildingWindowPoint, MouseButton.Left);
        Assert.That(canvas.SelectedElement, Is.EqualTo(building.Key));
        Assert.That(list.SelectedItem, Is.EqualTo(building));

        list.Focus();
        var nextIndex = list.SelectedIndex + 1 < list.Items.Count ? list.SelectedIndex + 1 : list.SelectedIndex - 1;
        window.KeyPress(nextIndex > list.SelectedIndex ? Key.Down : Key.Up, RawInputModifiers.None,
            nextIndex > list.SelectedIndex ? PhysicalKey.ArrowDown : PhysicalKey.ArrowUp, null);
        Assert.That(canvas.SelectedElement, Is.EqualTo(cityVm.SelectedItem!.Key));
        list.SelectedItem = building;
        window.UpdateLayout();

        var invalid = File.ReadAllBytes(CityFixture("seed-0.city.json"));
        invalid[0] = 0xff;
        Assert.Throws<CityViewerOpenException>(() => new CityDocumentReader().ReadBytes(invalid));
        Assert.That(cityVm.Snapshot, Is.SameAs(city));
        Assert.That(canvas.Snapshot, Is.SameAs(city));
        Assert.That(canvas.SelectedElement, Is.EqualTo(building.Key));

        var dungeon = new DungeonDocumentReader().ReadBytes(
            File.ReadAllBytes(DungeonFixture("golden-42.dungeon.json")));
        window.ShowDungeonSnapshot(dungeon);
        Assert.That(cityPane.IsVisible, Is.False);
        Assert.That(dungeonPane.IsVisible, Is.True);
        window.ShowCitySnapshot(city);
        Assert.That(cityPane.IsVisible, Is.True);
        Assert.That(dungeonPane.IsVisible, Is.False);

        window.FindControl<Button>("ReturnToWorldFromCityButton")!.RaiseEvent(
            new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        window.UpdateLayout();
        Assert.That(cityPane.IsVisible, Is.False);
        Assert.That(window.FindControl<Grid>("WorldContent")!.IsEnabled, Is.True);
        Assert.That(map.SuppressAutoFit, Is.False);
        Assert.That(map.Zoom, Is.EqualTo(mapZoom));
        Assert.That(map.Pan, Is.EqualTo(mapPan));
        Assert.That(world.SelectedEntityIdentity, Is.EqualTo(worldSelection));
        Assert.That(world.ComparisonHeadline, Is.EqualTo(comparison));
        Assert.That(Avalonia.Controls.TopLevel.GetTopLevel(window)?.FocusManager?.GetFocusedElement(), Is.SameAs(worldFocus));
    }

    [AvaloniaTest]
    public void CityOpensFromDungeonAndReturnRestoresOriginalWorldFocus()
    {
        var world = MainWindowViewModel.LoadBundledDemo(Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "demo"));
        var window = new MainWindow(world) { Width = 1280, Height = 800 };
        window.Show();
        window.UpdateLayout();
        var worldFocus = window.FindControl<Button>("OpenDungeonButton")!;
        worldFocus.Focus();

        var dungeon = new DungeonDocumentReader().ReadBytes(
            File.ReadAllBytes(DungeonFixture("golden-42.dungeon.json")));
        window.ShowDungeonSnapshot(dungeon, worldFocus);
        var city = new CityDocumentReader().ReadBytes(File.ReadAllBytes(CityFixture("seed-minus-1.city.json")));
        window.ShowCitySnapshot(city);
        window.UpdateLayout();

        Assert.That(window.FindControl<Border>("DungeonPane")!.IsVisible, Is.False);
        Assert.That(window.FindControl<Border>("CityPane")!.IsVisible, Is.True);
        Assert.That(((CityPaneViewModel)window.FindControl<Border>("CityPane")!.DataContext!).SeedSummary,
            Is.EqualTo("Seed · -1"));

        window.FindControl<Button>("ReturnToWorldFromCityButton")!.RaiseEvent(
            new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Assert.That(Avalonia.Controls.TopLevel.GetTopLevel(window)?.FocusManager?.GetFocusedElement(), Is.SameAs(worldFocus));
        Assert.That(window.FindControl<Border>("CityPane")!.IsVisible, Is.False);
    }
}
