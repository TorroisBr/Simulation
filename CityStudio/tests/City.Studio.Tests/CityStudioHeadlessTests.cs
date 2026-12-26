using Avalonia.Headless.NUnit;
using Avalonia.Threading;
using City.Core;
using City.ProjectFiles;
using City.Studio;
using System.Globalization;
using NUnit.Framework;
using Simulation.Ui.Viewport;

namespace City.Studio.Tests;

[TestFixture]
public sealed class CityStudioHeadlessTests
{
    [AvaloniaTest]
    public void Parcel_edge_preview_button_uses_selected_lot_and_clears_on_deselect()
    {
        var window = new MainWindow();
        window.Generate();
        var snapshot = window.Session.Current!;
        var lot = snapshot.Document.Lots[0];
        var item = FindDisplayedItem(window, CityEntityKind.Lot, lot.Id!);
        window.ElementsList.SelectedItem = item;
        Assert.That(window.Session.Selection?.Id, Is.EqualTo(lot.Id));
        Assert.That(window.ParcelPreviewButton.IsEnabled, Is.True);
        window.ParcelEdgeCoordinate.Text = (lot.Rect.XMin + 100).ToString(CultureInfo.InvariantCulture);
        window.ParcelPreviewButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Assert.That(window.ActiveParcelPreview, Is.Not.Null);
        Assert.That(window.ActiveParcelPreview!.Snapshot, Is.SameAs(snapshot));
        window.ElementsList.SelectedItem = null;
        Assert.That(window.ActiveParcelPreview, Is.Null);
        window.Close();
    }

    [AvaloniaTest]
    public void Invalid_parcel_edge_input_clears_the_visible_preview_and_canvas_overlay()
    {
        var window = new MainWindow();
        window.Generate();
        var snapshot = window.Session.Current!;
        var lot = snapshot.Document.Lots[0];
        window.ElementsList.SelectedItem = FindDisplayedItem(window, CityEntityKind.Lot, lot.Id!);
        window.ParcelEdgeCoordinate.Text = (lot.Rect.XMin + 100).ToString(CultureInfo.InvariantCulture);
        window.ParcelPreviewButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

        Assert.That(window.ActiveParcelPreview, Is.Not.Null);
        Assert.That(window.CanvasParcelPreview, Is.SameAs(window.ActiveParcelPreview));
        Assert.That(window.ParcelPreviewSummary, Is.Not.Empty);

        window.ParcelEdgeCoordinate.Text = lot.Rect.XMax.ToString(CultureInfo.InvariantCulture);
        window.ParcelPreviewButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

        Assert.That(window.ActiveParcelPreview, Is.Null);
        Assert.That(window.CanvasParcelPreview, Is.Null);
        Assert.That(window.ParcelPreviewSummary, Is.Empty);
        window.Close();
    }

    [AvaloniaTest]
    public void Parcel_edge_preview_summary_reports_computed_frontage_crossings_and_impacted_footprints()
    {
        var window = new MainWindow();
        window.Generate();
        var snapshot = window.Session.Current!;
        var building = snapshot.Document.Buildings.First(item =>
        {
            var lot = snapshot.Document.Lots.First(candidate => candidate.Id == item.LotId);
            return item.Rect.XMax + 1 < lot.Rect.XMax;
        });
        var selectedLot = snapshot.Document.Lots.Single(item => item.Id == building.LotId);
        window.ElementsList.SelectedItem = FindDisplayedItem(window, CityEntityKind.Lot, selectedLot.Id!);
        window.ParcelEdgeCoordinate.Text = (building.Rect.XMax + 1).ToString(CultureInfo.InvariantCulture);
        window.ParcelPreviewButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

        var preview = window.ActiveParcelPreview;
        Assert.That(preview, Is.Not.Null);
        Assert.That(preview!.AffectedBuildings, Does.Contain(building.Id));
        Assert.That(window.CanvasParcelPreview, Is.SameAs(preview));
        Assert.That(window.ParcelPreviewSummary, Does.Contain("Frontage:"));
        Assert.That(window.ParcelPreviewSummary, Does.Contain("crossings:"));
        Assert.That(window.ParcelPreviewSummary, Does.Contain("affected buildings:"));
        Assert.That(window.ParcelPreviewSummary, Does.Contain("affected lots:"));
        Assert.That(window.ParcelPreviewSummary, Does.Contain(building.Id!));
        foreach (var id in preview.SharedFrontage.Concat(preview.Crossings).Concat(preview.AffectedLots))
            Assert.That(window.ParcelPreviewSummary, Does.Contain(id));
        window.Close();
    }

    [AvaloniaTest]
    public void Parcel_edge_preview_uses_road_surface_face_for_typed_frontage()
    {
        var window = new MainWindow();
        window.Generate();
        var snapshot = window.Session.Current!;
        var document = snapshot.Document;
        var lot = document.Lots.Single(item => item.Id == "l-0-0-0-0");

        Assert.That(lot.FrontStreetId, Is.EqualTo("h-0-0"));
        Assert.That(lot.Rect.YMin, Is.EqualTo(800));
        Assert.That(CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Top,
            lot.Rect.YMax - 100, out var preview), Is.True);
        Assert.That(preview!.SharedFrontage, Does.Contain(lot.FrontStreetId));
        window.Close();
    }

    [AvaloniaTest]
    public void Parcel_edge_preview_reports_a_building_when_its_footprint_is_partially_clipped()
    {
        var window = new MainWindow();
        window.Generate();
        var snapshot = window.Session.Current!;
        var document = snapshot.Document;
        var building = document.Buildings.Single(item => item.Id == "f-0-0-0-0");
        var lot = document.Lots.Single(item => item.Id == building.LotId);
        var clippedLeft = building.Rect.XMax - 1;

        Assert.That(lot.Rect.XMin, Is.LessThanOrEqualTo(building.Rect.XMin));
        Assert.That(lot.Rect.XMax, Is.GreaterThanOrEqualTo(building.Rect.XMax));
        Assert.That(lot.Rect.YMin, Is.LessThanOrEqualTo(building.Rect.YMin));
        Assert.That(lot.Rect.YMax, Is.GreaterThanOrEqualTo(building.Rect.YMax));
        Assert.That(CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Left,
            clippedLeft, out var preview), Is.True);
        Assert.That(preview!.Candidate.XMin, Is.EqualTo(clippedLeft));
        Assert.That(preview.AffectedBuildings, Does.Contain(building.Id));
        window.Close();
    }

    [AvaloniaTest]
    public void Parcel_edge_preview_summary_identifies_a_neighboring_lot_affected_by_expansion()
    {
        var window = new MainWindow();
        window.Generate();
        var snapshot = window.Session.Current!;
        CityLot? selectedLot = null;
        CityLot? affectedNeighbor = null;
        CityParcelPreview? expectedPreview = null;
        long edgeCoordinate = 0;

        foreach (var lot in snapshot.Document.Lots)
        {
            var block = snapshot.Document.Blocks.Single(item => item.Id == lot.BlockId);
            var candidateCoordinate = block.Rect.XMin + 1;
            foreach (var neighbor in snapshot.Document.Lots.Where(item => item.Id != lot.Id &&
                         item.Rect.YMin < lot.Rect.YMax && lot.Rect.YMin < item.Rect.YMax))
            {
                if (CityParcelPreviewFactory.TryCreate(snapshot, lot, CityParcelEdge.Left, candidateCoordinate, out var candidate) &&
                    candidate!.AffectedLots.Contains(neighbor.Id!))
                {
                    selectedLot = lot;
                    affectedNeighbor = neighbor;
                    expectedPreview = candidate;
                    edgeCoordinate = candidateCoordinate;
                    break;
                }
            }
            if (expectedPreview is not null) break;
        }

        Assert.That(expectedPreview, Is.Not.Null, "Seed 0 should provide a valid edge expansion that overlaps a neighboring lot.");
        window.ElementsList.SelectedItem = FindDisplayedItem(window, CityEntityKind.Lot, selectedLot!.Id!);
        window.ParcelEdgeCoordinate.Text = edgeCoordinate.ToString(CultureInfo.InvariantCulture);
        window.ParcelPreviewButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));

        Assert.That(window.ActiveParcelPreview, Is.Not.Null);
        Assert.That(window.ActiveParcelPreview!.AffectedLots, Does.Contain(affectedNeighbor!.Id));
        Assert.That(window.ParcelPreviewSummary, Does.Contain(affectedNeighbor.Id!));
        window.Close();
    }

    private static CitySelectionItem FindDisplayedItem(MainWindow window, CityEntityKind kind, string id) =>
        window.ElementsList.ItemsSource!.Cast<CitySelectionItem>()
            .Single(item => item.Kind == kind && StringComparer.Ordinal.Equals(item.Id, id));

    [AvaloniaTest]
    public void Main_window_is_constructible_with_a_keyboard_accessible_element_list()
    {
        var window = new MainWindow();
        Assert.That(window.Title, Is.EqualTo("City Studio"));
        Assert.That(window.Content, Is.Not.Null);
        window.Close();
    }

    [AvaloniaTest]
    public void Invalid_generate_and_open_leave_snapshot_camera_and_selection_unchanged()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var camera), Is.True);
        session.SetCamera(snapshot, camera);
        var building = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;
        Assert.That(session.Select(snapshot, building).Succeeded, Is.True);
        var lot = session.GetRelatedLinks(snapshot, building).Single(link => link.Target.Kind == CityEntityKind.Lot).Target;
        Assert.That(session.Navigate(snapshot, lot).Succeeded, Is.True);
        var trail = session.NavigationTrail.ToArray();

        var invalidInput = session.Generate("-0");
        Assert.That(invalidInput.Error?.Code, Is.EqualTo("city.invalid-input"));
        Assert.That(session.Current, Is.SameAs(snapshot));
        Assert.That(session.Camera, Is.EqualTo(camera));
        Assert.That(session.SelectionId, Is.EqualTo("l-0-0-0-0"));
        Assert.That(session.NavigationTrail.Zip(trail).All(pair => ReferenceEquals(pair.First, pair.Second)), Is.True);

        var path = Path.Combine(Path.GetTempPath(), "bad-city-" + Guid.NewGuid().ToString("N") + ".city.json");
        try
        {
            File.WriteAllText(path, "{");
            var failedOpen = session.Open(path);
            Assert.That(failedOpen.Error?.Code, Is.EqualTo("city.invalid-json"));
            Assert.That(session.Current, Is.SameAs(snapshot));
            Assert.That(session.Camera, Is.EqualTo(camera));
            Assert.That(session.SelectionId, Is.EqualTo("l-0-0-0-0"));
            Assert.That(session.NavigationTrail.Zip(trail).All(pair => ReferenceEquals(pair.First, pair.Second)), Is.True);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [AvaloniaTest]
    public void Regeneration_verifies_the_recorded_result_without_changing_the_open_view()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var camera), Is.True);
        session.SetCamera(snapshot, camera);
        var building = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;
        Assert.That(session.Select(snapshot, building).Succeeded, Is.True);
        Assert.That(session.Navigate(snapshot, session.GetRelatedLinks(snapshot, building).Single().Target).Succeeded, Is.True);

        var regenerated = session.Regenerate();

        Assert.That(regenerated.Succeeded, Is.True);
        Assert.That(session.Current, Is.SameAs(snapshot));
        Assert.That(session.Camera, Is.EqualTo(camera));
        Assert.That(session.SelectionId, Is.EqualTo("l-0-0-0-0"));
        Assert.That(session.NavigationTrail.Select(item => item.Id), Is.EqualTo(new[] { "f-0-0-0-0", "l-0-0-0-0" }));
    }

    [AvaloniaTest]
    public void Generate_action_verifies_the_displayed_seed_and_generates_when_seed_changes()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var window = new MainWindow(session);
        window.PublishCurrentSnapshot();
        var original = session.Current!;
        Assert.That(CityViewport.TryFit(original.Document, 1000, 700, out var camera), Is.True);
        session.SetCamera(original, camera);
        var building = CitySelection.Find(original, CityEntityKind.Building, "f-0-0-0-0")!;
        Assert.That(session.Select(original, building).Succeeded, Is.True);
        var lot = session.GetRelatedLinks(original, building).Single(link => link.Target.Kind == CityEntityKind.Lot).Target;
        Assert.That(session.Navigate(original, lot).Succeeded, Is.True);
        var trailBeforeSameSeed = session.NavigationTrail.ToArray();

        window.Generate();

        Assert.That(window.SeedInput.Text, Is.EqualTo("0"));
        Assert.That(window.StatusMessage, Does.Contain("Regeneration verified"));
        Assert.That(session.Current, Is.SameAs(original));
        Assert.That(session.Camera, Is.EqualTo(camera));
        Assert.That(session.SelectionId, Is.EqualTo("l-0-0-0-0"));
        Assert.That(session.NavigationTrail.Count, Is.EqualTo(trailBeforeSameSeed.Length));
        Assert.That(session.NavigationTrail.Zip(trailBeforeSameSeed).All(pair => ReferenceEquals(pair.First, pair.Second)), Is.True);

        window.SeedInput.Text = "-1";
        window.Generate();

        Assert.That(session.Current, Is.Not.SameAs(original));
        Assert.That(session.Current!.Document.Origin!.Seed, Is.EqualTo(-1));
        Assert.That(session.Selection, Is.Null);
        Assert.That(session.NavigationTrail, Is.Empty);
        Assert.That(session.Camera, Is.Null);
        Assert.That(window.SeedInput.Text, Is.EqualTo("-1"));
        window.Close();
    }

    [AvaloniaTest]
    public void Regeneration_mismatch_preserves_the_open_document_camera_and_selection()
    {
        var recorded = CityGenerator.TryGenerate(0).Document!;
        var alternate = CityGenerator.TryGenerate(-1).Document!;
        var mismatched = new CityDocument(
            recorded.DocumentId,
            recorded.Origin,
            alternate.Intersections,
            alternate.Streets,
            alternate.Blocks,
            alternate.Lots,
            alternate.Buildings);
        var encoded = CityProjectCodec.TryEncode(mismatched);
        Assert.That(encoded.Succeeded, Is.True);

        var path = Path.Combine(Path.GetTempPath(), "mismatched-city-" + Guid.NewGuid().ToString("N") + ".city.json");
        try
        {
            File.WriteAllBytes(path, encoded.Bytes!);
            var session = new CitySession();
            Assert.That(session.Open(path).Succeeded, Is.True);
            var window = new MainWindow(session);
            window.PublishCurrentSnapshot();
            Assert.That(window.SeedInput.Text, Is.EqualTo("0"));
            var snapshot = session.Current!;
            Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var camera), Is.True);
            session.SetCamera(snapshot, camera);
            var building = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;
            Assert.That(session.Select(snapshot, building).Succeeded, Is.True);
            Assert.That(session.Navigate(snapshot, session.GetRelatedLinks(snapshot, building).Single().Target).Succeeded, Is.True);

            window.Generate();
            Assert.That(window.StatusMessage, Does.Contain("city.regeneration-mismatch"));
            Assert.That(session.Current, Is.SameAs(snapshot));
            Assert.That(session.Camera, Is.EqualTo(camera));
            Assert.That(session.SelectionId, Is.EqualTo("l-0-0-0-0"));
            Assert.That(session.NavigationTrail.Select(item => item.Id), Is.EqualTo(new[] { "f-0-0-0-0", "l-0-0-0-0" }));
            window.Close();
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [AvaloniaTest]
    public void Fit_zoom_pan_and_selection_follow_the_shared_viewport_contract()
    {
        var generated = CityGenerator.TryGenerate(0);
        Assert.That(generated.Succeeded, Is.True);
        Assert.That(CityViewport.TryFit(generated.Document!, 1280, 720, out var fit), Is.True);
        Assert.That(fit.YDirection, Is.EqualTo(ViewportYDirection.Up));
        Assert.That(fit.Scale, Is.LessThanOrEqualTo(0.5));

        var anchor = new ViewportPoint(321, 271);
        Assert.That(fit.TryUnproject(anchor, out var beforeZoom), Is.True);
        Assert.That(CityViewport.TryZoom(fit, 3, anchor, out var zoomed), Is.True);
        Assert.That(zoomed.TryUnproject(anchor, out var afterZoom), Is.True);
        Assert.That(afterZoom.X, Is.EqualTo(beforeZoom.X).Within(1e-8));
        Assert.That(afterZoom.Y, Is.EqualTo(beforeZoom.Y).Within(1e-8));

        Assert.That(CityViewport.TryPan(zoomed, 14, -9, out var panned), Is.True);
        Assert.That(panned.Pan, Is.EqualTo(new ViewportPoint(zoomed.Pan.X + 14, zoomed.Pan.Y - 9)));

        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CitySelection.Pick(snapshot, 1744 + 10, 1572 + 10)?.Id, Is.EqualTo("f-0-0-0-0"));
        Assert.That(CitySelection.Pick(snapshot, 800, 400)?.Id, Is.EqualTo("h-0-0"));
        Assert.That(CitySelection.Pick(snapshot, 4300, 1000)?.Id, Is.EqualTo("l-0-0-0-0"));
        var list = CitySelection.CreateList(snapshot);
        Assert.That(list.Count, Is.EqualTo(57));
        Assert.That(list[0].Kind, Is.EqualTo(CityEntityKind.Building));
        Assert.That(CitySelection.BuildFacts(snapshot, CitySelection.Find(snapshot, CityEntityKind.Lot, "l-0-0-0-0")), Does.Contain("Front street: h-0-0"));
        Assert.That(CitySelection.BuildFacts(snapshot, CitySelection.Find(snapshot, CityEntityKind.Street, "h-0-0")), Does.Contain("Segment: 7800 × 800 cm"));
        Assert.That(CitySelection.BuildFacts(snapshot, CitySelection.Find(snapshot, CityEntityKind.Intersection, "n-0-0")), Does.Contain("Street surface: 800 × 800 cm"));
    }

    [AvaloniaTest]
    public void Canvas_selection_selects_the_matching_existing_element_list_item()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var window = new MainWindow(session);
        window.PublishCurrentSnapshot();

        var snapshot = session.Current!;
        var expected = window.ElementsList.ItemsSource!.Cast<CitySelectionItem>().Single(item => item.Id == "f-0-0-0-0");
        window.ElementsList.SelectedItem = expected;

        Assert.That(window.ElementsList.SelectedItem, Is.TypeOf<CitySelectionItem>());
        Assert.That(((CitySelectionItem)window.ElementsList.SelectedItem!).Id, Is.EqualTo(expected.Id));
        Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));
        Assert.That(window.CanvasSelectedId, Is.EqualTo("f-0-0-0-0"));
        Assert.That(window.InspectorText, Does.Contain(snapshot.Document.DocumentId));
        window.Close();
    }

    [AvaloniaTest]
    public void Friendly_labels_and_search_are_derived_and_carry_document_context()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        var items = CitySelection.CreateList(snapshot);
        var intersection = CitySelection.Find(snapshot, CityEntityKind.Intersection, "n-0-0")!;
        var horizontal = CitySelection.Find(snapshot, CityEntityKind.Street, "h-0-0")!;
        var vertical = CitySelection.Find(snapshot, CityEntityKind.Street, "v-0-0")!;
        var lot = CitySelection.Find(snapshot, CityEntityKind.Lot, "l-0-0-0-0")!;
        var building = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;

        Assert.That(items.Count, Is.EqualTo(57));
        Assert.That(items[0].Kind, Is.EqualTo(CityEntityKind.Building));
        Assert.That(intersection.FriendlyLabel, Is.EqualTo("Intersection, row 1, column 1"));
        Assert.That(intersection.ContextText, Does.Contain("Coordinates (400, 400) cm"));
        Assert.That(CitySelection.BuildFacts(snapshot, intersection), Does.Contain("Coordinates (400, 400) cm"));
        Assert.That(CitySelection.Search(snapshot, "Coordinates"), Is.Empty);
        Assert.That(horizontal.FriendlyLabel, Is.EqualTo("Horizontal street, row 1, span 1"));
        Assert.That(vertical.FriendlyLabel, Is.EqualTo("Vertical street, column 1, span 1"));
        Assert.That(lot.FriendlyLabel, Is.EqualTo("Lot 1, south side of block row 1, column 1"));
        Assert.That(building.FriendlyLabel, Is.EqualTo("Building 1, south side of block row 1, column 1"));
        Assert.That(building.DisplayText, Does.Contain("[f-0-0-0-0]"));
        Assert.That(building.DisplayText, Does.Contain(snapshot.Document.DocumentId));
        Assert.That(building.DisplayText, Does.Contain(snapshot.ResultSha256[..8]));
        Assert.That(building.ContextText, Does.Contain("Lot l-0-0-0-0"));
        Assert.That(CitySelection.BuildFacts(snapshot, building), Does.Contain(snapshot.ResultSha256));
        Assert.That(CitySelection.Search(snapshot, snapshot.Document.DocumentId), Is.Empty);
        Assert.That(CitySelection.Search(snapshot, snapshot.ResultSha256[..8]), Is.Empty);

        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            Assert.That(CitySelection.Search(snapshot, "INTERSECTION, ROW 1").Any(item => item.Id == "n-0-0"), Is.True);
            Assert.That(CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!.FriendlyLabel, Is.EqualTo(building.FriendlyLabel));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }

        var streetContextMatches = CitySelection.Search(snapshot, "h-0-0");
        Assert.That(streetContextMatches.Any(item => item.Kind == CityEntityKind.Street && item.Id == "h-0-0"), Is.True);
        Assert.That(streetContextMatches.Any(item => item.Kind == CityEntityKind.Lot && item.Id == "l-0-0-0-0"), Is.True);
        Assert.That(session.Current, Is.SameAs(snapshot));
    }

    [AvaloniaTest]
    public void Navigation_follows_only_existing_typed_references_and_back_restores_the_previous_item()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        var building = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;
        var buildingLinks = session.GetRelatedLinks(snapshot, building);
        Assert.That(buildingLinks.Select(link => (link.Relationship, link.Target.Kind, link.Target.Id)),
            Is.EqualTo(new[] { ("Lot", CityEntityKind.Lot, "l-0-0-0-0") }));

        Assert.That(session.Select(snapshot, building).Succeeded, Is.True);
        var lot = buildingLinks[0].Target;
        Assert.That(session.Navigate(snapshot, lot).Succeeded, Is.True);
        var lotLinks = session.GetRelatedLinks(snapshot, session.Selection!);
        Assert.That(lotLinks.Any(link => link.Target.Kind == CityEntityKind.Block && link.Target.Id == "b-0-0"), Is.True);
        Assert.That(lotLinks.Any(link => link.Target.Kind == CityEntityKind.Street && link.Target.Id == "h-0-0"), Is.True);
        Assert.That(lotLinks.Any(link => link.Target.Kind == CityEntityKind.Building && link.Target.Id == "f-0-0-0-0"), Is.True);

        var unrelatedIntersection = CitySelection.Find(snapshot, CityEntityKind.Intersection, "n-0-0")!;
        var rejected = session.Navigate(snapshot, unrelatedIntersection);
        Assert.That(rejected.Error?.Code, Is.EqualTo("city.relationship-not-found"));
        Assert.That(session.Selection!.Id, Is.EqualTo("l-0-0-0-0"));

        Assert.That(session.Back(snapshot).Succeeded, Is.True);
        Assert.That(session.Selection!.Kind, Is.EqualTo(CityEntityKind.Building));
        Assert.That(session.Selection.Id, Is.EqualTo("f-0-0-0-0"));
        Assert.That(session.NavigationTrail.Count, Is.EqualTo(1));

        var block = CitySelection.Find(snapshot, CityEntityKind.Block, "b-0-0")!;
        Assert.That(session.Select(snapshot, block).Succeeded, Is.True);
        Assert.That(session.NavigationTrail.Count, Is.EqualTo(1));
        Assert.That(session.Selection!.Id, Is.EqualTo(block.Id));
    }

    [AvaloniaTest]
    public void Breadcrumb_rejects_a_reused_history_position_with_a_different_entry_identity()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        var displayedEntry = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;
        Assert.That(session.Select(snapshot, displayedEntry).Succeeded, Is.True);

        var replacementEntry = CitySelection.Find(snapshot, CityEntityKind.Block, "b-0-0")!;
        Assert.That(session.Select(snapshot, replacementEntry).Succeeded, Is.True);
        var selectionBefore = session.Selection;
        var trailBefore = session.NavigationTrail.ToArray();

        var staleBreadcrumb = session.NavigateToTrail(snapshot, 0, displayedEntry);

        Assert.That(staleBreadcrumb.Error?.Code, Is.EqualTo("city.stale-action"));
        Assert.That(session.Selection, Is.SameAs(selectionBefore));
        Assert.That(session.NavigationTrail.Count, Is.EqualTo(trailBefore.Length));
        Assert.That(session.NavigationTrail[0].Kind, Is.EqualTo(trailBefore[0].Kind));
        Assert.That(session.NavigationTrail[0].Id, Is.EqualTo(trailBefore[0].Id));
    }

    [AvaloniaTest]
    public void Reopening_identical_bytes_rejects_actions_bound_to_the_previous_snapshot_instance()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var original = session.Current!;
        var originalBuilding = CitySelection.Find(original, CityEntityKind.Building, "f-0-0-0-0")!;
        Assert.That(session.Select(original, originalBuilding).Succeeded, Is.True);
        var originalLot = session.GetRelatedLinks(original, originalBuilding).Single().Target;
        Assert.That(session.Navigate(original, originalLot).Succeeded, Is.True);
        Assert.That(CityViewport.TryFit(original.Document, 1000, 700, out var oldCamera), Is.True);
        Assert.That(session.SetCamera(original, oldCamera), Is.True);
        var encoded = CityProjectCodec.TryEncode(original.Document);
        Assert.That(encoded.Succeeded, Is.True);

        var path = Path.Combine(Path.GetTempPath(), "identical-city-" + Guid.NewGuid().ToString("N") + ".city.json");
        try
        {
            File.WriteAllBytes(path, encoded.Bytes!);
            Assert.That(session.Open(path).Succeeded, Is.True);
            var reopened = session.Current!;
            Assert.That(reopened, Is.Not.SameAs(original));
            Assert.That(reopened.Document.DocumentId, Is.EqualTo(original.Document.DocumentId));
            Assert.That(reopened.ResultSha256, Is.EqualTo(original.ResultSha256));

            Assert.That(CityViewport.TryFit(reopened.Document, 900, 600, out var currentCamera), Is.True);
            Assert.That(session.SetCamera(reopened, currentCamera), Is.True);
            var currentBlock = CitySelection.Find(reopened, CityEntityKind.Block, "b-1-1")!;
            Assert.That(session.Select(reopened, currentBlock).Succeeded, Is.True);
            var currentTrail = session.NavigationTrail.ToArray();
            var currentSelection = session.Selection;

            Assert.That(session.Select(original, originalBuilding).Error?.Code, Is.EqualTo("city.stale-action"));
            Assert.That(session.Navigate(original, originalLot).Error?.Code, Is.EqualTo("city.stale-action"));
            Assert.That(session.Back(original).Error?.Code, Is.EqualTo("city.stale-action"));
            Assert.That(session.SetCamera(original, oldCamera), Is.False);
            Assert.That(session.NavigateToTrail(original, 0, originalBuilding).Error?.Code, Is.EqualTo("city.stale-action"));
            Assert.That(session.Selection, Is.SameAs(currentSelection));
            Assert.That(session.NavigationTrail.Zip(currentTrail).All(pair => ReferenceEquals(pair.First, pair.Second)), Is.True);
            Assert.That(session.Camera, Is.EqualTo(currentCamera));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [AvaloniaTest]
    public void Selection_hidden_by_search_remains_visible_in_a_separate_keyboard_list_row()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var window = new MainWindow(session);
        window.PublishCurrentSnapshot();
        var snapshot = session.Current!;
        var building = CitySelection.Find(snapshot, CityEntityKind.Building, "f-0-0-0-0")!;

        window.SearchInput.Text = "no supported element has this text";
        window.SelectById(snapshot, building.Id);

        Assert.That(window.SearchInput.Text, Is.EqualTo("no supported element has this text"));
        Assert.That(window.ElementsList.ItemsSource!.Cast<CitySelectionItem>(), Is.Empty);
        Assert.That(window.PinnedSelectionList.IsVisible, Is.True);
        Assert.That(window.PinnedSelectionList.SelectedItem, Is.TypeOf<CitySelectionItem>());
        Assert.That(((CitySelectionItem)window.PinnedSelectionList.SelectedItem!).Id, Is.EqualTo(building.Id));
        Assert.That(window.CanvasSelectedId, Is.EqualTo(building.Id));
        Assert.That(window.InspectorText, Does.Contain(snapshot.Document.DocumentId));

        window.PinnedSelectionList.SelectedItem = null;
        Assert.That(session.Selection, Is.Null);
        Assert.That(session.NavigationTrail, Is.Empty);
        Assert.That(window.CanvasSelectedId, Is.Null);
        Assert.That(window.ElementsList.SelectedItem, Is.Null);
        Assert.That(window.PinnedSelectionList.SelectedItem, Is.Null);
        Assert.That(window.InspectorText, Does.Not.Contain($"Stable ID: {building.Id}"));

        window.SearchInput.Text = building.Id;
        Dispatcher.UIThread.RunJobs();
        Assert.That(window.PinnedSelectionList.IsVisible, Is.False);
        Assert.That(window.ElementsList.ItemsSource!.Cast<CitySelectionItem>().Count(item => item.Id == building.Id), Is.EqualTo(1));
        Assert.That(window.ElementsList.SelectedItem, Is.Null);

        window.ElementsList.SelectedItem = window.ElementsList.ItemsSource!.Cast<CitySelectionItem>().Single(item => item.Id == building.Id);
        Assert.That(((CitySelectionItem)window.ElementsList.SelectedItem!).Id, Is.EqualTo(building.Id));
        Assert.That(session.SelectionId, Is.EqualTo(building.Id));
        window.ElementsList.SelectedItem = null;
        Assert.That(session.Selection, Is.Null);
        Assert.That(window.PinnedSelectionList.SelectedItem, Is.Null);
        Assert.That(window.CanvasSelectedId, Is.Null);
        Assert.That(window.InspectorText, Does.Not.Contain($"Stable ID: {building.Id}"));
        window.Close();
    }

    [AvaloniaTest]
    public void Reveal_pans_validated_bounds_into_the_view_without_changing_scale()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        var targetRecord = snapshot.Document.Buildings.Last();
        var target = CitySelection.Find(snapshot, CityEntityKind.Building, targetRecord.Id!)!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 800, 600, out var fit), Is.True);
        Assert.That(CityViewport.TryPan(fit, -30000, 30000, out var offscreen), Is.True);

        Assert.That(CityViewport.TryReveal(snapshot, target, offscreen, 800, 600, out var revealed), Is.True);
        Assert.That(revealed.Scale, Is.EqualTo(offscreen.Scale));
        Assert.That(revealed.Pan, Is.Not.EqualTo(offscreen.Pan));

        var bounds = targetRecord.Rect;
        Assert.That(revealed.TryProject(new ViewportPoint(bounds.XMin, bounds.YMax), out var first), Is.True);
        Assert.That(revealed.TryProject(new ViewportPoint(bounds.XMax, bounds.YMin), out var second), Is.True);
        var left = Math.Min(first.X, second.X);
        var right = Math.Max(first.X, second.X);
        var top = Math.Min(first.Y, second.Y);
        var bottom = Math.Max(first.Y, second.Y);
        Assert.That(left, Is.GreaterThanOrEqualTo(24d - 1e-8));
        Assert.That(right, Is.LessThanOrEqualTo(800d - 24d + 1e-8));
        Assert.That(top, Is.GreaterThanOrEqualTo(24d - 1e-8));
        Assert.That(bottom, Is.LessThanOrEqualTo(600d - 24d + 1e-8));

        Assert.That(CityViewport.TryReveal(snapshot, target, fit, 0, 600, out var unchanged), Is.False);
        Assert.That(unchanged, Is.EqualTo(fit));
    }

    [AvaloniaTest]
    public void Validation_diagnostic_message_is_primary_and_code_pointer_remain_visible()
    {
        var window = new MainWindow();
        window.SeedInput.Text = "-0";
        window.Generate();
        Assert.That(window.StatusMessage, Does.StartWith("Enter a canonical signed decimal Int64 seed."));
        Assert.That(window.StatusMessage, Does.Contain("city.invalid-input"));
        Assert.That(window.StatusMessage, Does.Contain("/seed"));
        window.Close();
    }
}
