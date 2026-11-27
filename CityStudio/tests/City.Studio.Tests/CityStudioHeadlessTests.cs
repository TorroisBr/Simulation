using Avalonia.Headless.NUnit;
using City.Core;
using City.ProjectFiles;
using City.Studio;
using NUnit.Framework;
using Simulation.Ui.Viewport;

namespace City.Studio.Tests;

[TestFixture]
public sealed class CityStudioHeadlessTests
{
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
        var snapshot = session.Current;
        Assert.That(CityViewport.TryFit(snapshot!.Document, 1000, 700, out var camera), Is.True);
        session.SetCamera(camera);
        session.Select("f-0-0-0-0");

        var invalidInput = session.Generate("-0");
        Assert.That(invalidInput.Error?.Code, Is.EqualTo("city.invalid-input"));
        Assert.That(session.Current, Is.SameAs(snapshot));
        Assert.That(session.Camera, Is.EqualTo(camera));
        Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));

        var path = Path.Combine(Path.GetTempPath(), "bad-city-" + Guid.NewGuid().ToString("N") + ".city.json");
        try
        {
            File.WriteAllText(path, "{");
            var failedOpen = session.Open(path);
            Assert.That(failedOpen.Error?.Code, Is.EqualTo("city.invalid-json"));
            Assert.That(session.Current, Is.SameAs(snapshot));
            Assert.That(session.Camera, Is.EqualTo(camera));
            Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));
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
        var snapshot = session.Current;
        Assert.That(CityViewport.TryFit(snapshot!.Document, 1000, 700, out var camera), Is.True);
        session.SetCamera(camera);
        session.Select("f-0-0-0-0");

        var regenerated = session.Regenerate();

        Assert.That(regenerated.Succeeded, Is.True);
        Assert.That(session.Current, Is.SameAs(snapshot));
        Assert.That(session.Camera, Is.EqualTo(camera));
        Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));
    }

    [AvaloniaTest]
    public void Generate_action_verifies_the_displayed_seed_and_generates_when_seed_changes()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var window = new MainWindow(session);
        window.PublishCurrentSnapshot();
        var original = session.Current;
        Assert.That(CityViewport.TryFit(original!.Document, 1000, 700, out var camera), Is.True);
        session.SetCamera(camera);
        session.Select("f-0-0-0-0");

        window.Generate();

        Assert.That(window.SeedInput.Text, Is.EqualTo("0"));
        Assert.That(window.StatusMessage, Does.Contain("Regeneration verified"));
        Assert.That(session.Current, Is.SameAs(original));
        Assert.That(session.Camera, Is.EqualTo(camera));
        Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));

        window.SeedInput.Text = "-1";
        window.Generate();

        Assert.That(session.Current, Is.Not.SameAs(original));
        Assert.That(session.Current!.Document.Origin!.Seed, Is.EqualTo(-1));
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
            var snapshot = session.Current;
            Assert.That(CityViewport.TryFit(snapshot!.Document, 1000, 700, out var camera), Is.True);
            session.SetCamera(camera);
            session.Select("f-0-0-0-0");

            window.Generate();
            Assert.That(window.StatusMessage, Does.Contain("city.regeneration-mismatch"));
            Assert.That(session.Current, Is.SameAs(snapshot));
            Assert.That(session.Camera, Is.EqualTo(camera));
            Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));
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

        Assert.That(CitySelection.Pick(generated.Document!, 1744 + 10, 1572 + 10)?.Id, Is.EqualTo("f-0-0-0-0"));
        Assert.That(CitySelection.Pick(generated.Document!, 800, 400)?.Id, Is.EqualTo("h-0-0"));
        Assert.That(CitySelection.Pick(generated.Document!, 4300, 1000)?.Id, Is.EqualTo("l-0-0-0-0"));
        var list = CitySelection.CreateList(generated.Document!);
        Assert.That(list.Count, Is.EqualTo(57));
        Assert.That(list[0].Kind, Is.EqualTo("building"));
        Assert.That(CitySelection.BuildFacts(generated.Document!, CitySelection.Find(generated.Document!, "l-0-0-0-0")), Does.Contain("Front street: h-0-0"));
        Assert.That(CitySelection.BuildFacts(generated.Document!, CitySelection.Find(generated.Document!, "h-0-0")), Does.Contain("Segment: 7800 × 800 cm"));
        Assert.That(CitySelection.BuildFacts(generated.Document!, CitySelection.Find(generated.Document!, "n-0-0")), Does.Contain("Street surface: 800 × 800 cm"));
    }

    [AvaloniaTest]
    public void Canvas_selection_selects_the_matching_existing_element_list_item()
    {
        var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var window = new MainWindow(session);
        window.PublishCurrentSnapshot();

        window.SelectById("f-0-0-0-0");

        var expected = window.ElementsList.ItemsSource!.Cast<CitySelectionItem>().Single(item => item.Id == "f-0-0-0-0");
        Assert.That(window.ElementsList.SelectedItem, Is.SameAs(expected));
        Assert.That(session.SelectionId, Is.EqualTo("f-0-0-0-0"));
        window.Close();
    }
}
