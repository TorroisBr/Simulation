using Avalonia;
using System.Runtime.InteropServices;
using Avalonia.Headless.NUnit;
using City.ProjectFiles;
using City.Core;
using NUnit.Framework;

namespace City.Studio.Tests;

[TestFixture]
public sealed class CityImageExportTests
{
    [AvaloniaTest]
    public void Invalid_dimensions_are_rejected_before_rendering()
    {
        using var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var transform), Is.True);
        Assert.Throws<ArgumentException>(() => CityImageExport.Render(snapshot, transform, new Size(0, 700), 1, CityMapLayers.All));
        Assert.Throws<ArgumentException>(() => CityImageExport.Render(snapshot, transform, new Size(10000, 700), 2, CityMapLayers.All));
    }

    [AvaloniaTest]
    public void Physical_png_dimensions_include_separate_legend_at_each_dpi()
    {
        using var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var transform), Is.True);
        foreach (var dpi in new[] { 1d, 1.5d })
        {
            var legend = CityImageExport.BuildLegend(snapshot, transform, dpi, CityMapLayers.All);
            Assert.That(legend[0], Does.Contain(snapshot.Document.DocumentId).And.Contain("seed 0"));
            Assert.That(legend[1], Does.Contain($"{1 / (transform.Scale * dpi):G8} cm/pixel"));
            Assert.That(legend[2], Does.Contain(snapshot.ResultSha256));
            var png = CityImageExport.Render(snapshot, transform, new Size(1000, 700), dpi, CityMapLayers.All);
            Assert.That(png.Length, Is.GreaterThanOrEqualTo(24), "Renderer must produce a PNG with an IHDR.");
            Assert.That(png.Take(8), Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            int Width(int offset) => System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset, 4));
            Assert.That(Width(16), Is.EqualTo((int)(1000 * dpi)));
            Assert.That(Width(20), Is.EqualTo((int)(776 * dpi)));
            var withoutBuildings = CityImageExport.Render(snapshot, transform, new Size(1000, 700), dpi, CityMapLayers.Blocks);
            Assert.That(withoutBuildings, Is.Not.EqualTo(png));
        }
    }

    [AvaloniaTest]
    public void Exported_png_contains_selected_street_and_lot_pixels()
    {
        using var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var transform), Is.True);
        foreach (var layer in new[] { CityMapLayers.Streets, CityMapLayers.Lots })
        {
            var png = CityImageExport.Render(snapshot, transform, new Size(1000, 700), 1, layer);
            using var image = SkiaSharp.SKBitmap.Decode(png);
            Assert.That(image, Is.Not.Null);
            var color = layer == CityMapLayers.Streets
                ? new SkiaSharp.SKColor(0x52, 0x65, 0x75)
                : new SkiaSharp.SKColor(0xA9, 0xC8, 0x9A);
            Assert.That(ContainsColor(image!, color, 700), Is.True, $"Missing {layer} pixels");
            var excluded = CityImageExport.Render(snapshot, transform, new Size(1000, 700), 1, CityMapLayers.Blocks);
            using var without = SkiaSharp.SKBitmap.Decode(excluded);
            Assert.That(ContainsColor(without!, color, 700), Is.False);
        }
    }

    [AvaloniaTest]
    public async Task Dialog_exclusions_reach_png_and_do_not_leave_street_or_lot_pixels()
    {
        using var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var transform), Is.True);
        var owner = new Avalonia.Controls.Window();
        owner.Show();
        try
        {
            var dialog = new CityLayerDialog();
            var result = dialog.ShowDialog<CityMapLayers?>(owner);
            var panel = (Avalonia.Controls.StackPanel)dialog.Content!;
            var boxes = panel.Children.OfType<Avalonia.Controls.CheckBox>().ToArray();
            foreach (var box in boxes)
                if (Equals(box.Content, "Streets") || Equals(box.Content, "Lots")) box.IsChecked = false;
            var export = panel.Children.OfType<Avalonia.Controls.Button>().Single(b => Equals(b.Content, "Export"));
            export.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            var selected = await result;
            Assert.That(selected, Is.EqualTo(CityMapLayers.Blocks | CityMapLayers.Buildings));
            using var excluded = SkiaSharp.SKBitmap.Decode(CityImageExport.Render(snapshot, transform, new Size(1000, 700), 1, selected!.Value));
            using var included = SkiaSharp.SKBitmap.Decode(CityImageExport.Render(snapshot, transform, new Size(1000, 700), 1, CityMapLayers.All));
            foreach (var color in new[] { new SkiaSharp.SKColor(0x52, 0x65, 0x75), new SkiaSharp.SKColor(0xA9, 0xC8, 0x9A) })
            {
                Assert.That(ContainsColor(included!, color, 700), Is.True);
                Assert.That(ContainsColor(excluded!, color, 700), Is.False);
            }
        }
        finally { owner.Close(); }
    }

    private static bool ContainsColor(SkiaSharp.SKBitmap image, SkiaSharp.SKColor color, int height)
    {
        for (int y = 0; y < height; y++)
            for (int x = 0; x < image.Width; x++)
                if (image.GetPixel(x, y) == color) return true;
        return false;
    }

    [Test]
    [Platform("Win")]
    public void Publication_rejects_existing_destination_and_stale_snapshot()
    {
        var root = Directory.CreateTempSubdirectory("city-image-test-").FullName;
        try
        {
            var city = Path.Combine(root, "town.city.json");
            File.WriteAllBytes(city, CityProjectCodec.TryEncode(CityGenerator.TryGenerate(0).Document).Bytes!);
            using var store = new CityCompanionStore(city);
            var path = Path.Combine(root, "map.png");
            File.WriteAllBytes(path, new byte[] { 1, 2 });
            Assert.Throws<IOException>(() => store.PublishImage(path, new byte[] { 3 }, () => true));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 1, 2 }));
            var absent = Path.Combine(root, "new.png");
            Assert.Throws<IOException>(() => store.PublishImage(absent, new byte[] { 3 }, () => false));
            Assert.That(File.Exists(absent), Is.False);
            Assert.That(Directory.GetFiles(root), Has.Length.EqualTo(2));
            var raced = Path.Combine(root, "race.png");
            Assert.Throws<IOException>(() => store.PublishImage(raced, new byte[] { 3 }, () =>
            {
                File.WriteAllBytes(raced, new byte[] { 9 });
                return true;
            }));
            Assert.That(File.ReadAllBytes(raced), Is.EqualTo(new byte[] { 9 }));
            var cancelled = Path.Combine(root, "cancelled.png");
            Assert.Throws<IOException>(() => store.PublishImage(cancelled, new byte[] { 3 },
                () => throw new IOException("Injected failure")));
            Assert.That(File.Exists(cancelled), Is.False);
            Assert.That(Directory.GetFiles(root, ".city-image-*"), Is.Empty);
            Assert.Throws<IOException>(() => store.PublishImage(city, new byte[] { 3 }, () => true));
            Assert.Throws<IOException>(() => store.PublishImage(Path.Combine(root, "town.city.authoring.json"), new byte[] { 3 }, () => true));
            store.PublishImage(absent, new byte[] { 3 }, () => true);
            Assert.That(File.ReadAllBytes(absent), Is.EqualTo(new byte[] { 3 }));
        }
        finally { Directory.Delete(root, recursive: true); }
    }
    [AvaloniaTest]
    public void Shared_scene_projects_geometry_in_layer_order()
    {
        using var session = new CitySession();
        Assert.That(session.Generate("0").Succeeded, Is.True);
        var snapshot = session.Current!;
        Assert.That(CityViewport.TryFit(snapshot.Document, 1000, 700, out var transform), Is.True);
        using var bitmap = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(1000, 700));
        using var context = bitmap.CreateDrawingContext();
        var rows = new List<(string Layer, CityRect World, Rect Screen)>();
        CityCanvas.DrawScene(context, snapshot.Document, transform, null, CityMapLayers.All,
            (layer, world, screen) => rows.Add((layer, world, screen)));
        var city = snapshot.Document;
        Assert.That(rows.Select(r => r.Layer).Distinct(), Is.EqualTo(new[] { "Blocks", "Lots", "Streets", "Buildings" }));
        Assert.That(rows.First().World, Is.EqualTo(city.Blocks[0].Rect));
        Assert.That(rows.Last().World, Is.EqualTo(city.Buildings[^1].Rect));
        foreach (var row in rows)
        {
            Assert.That(transform.TryProject(new Simulation.Ui.Viewport.ViewportPoint(row.World.XMin, row.World.YMax), out var a), Is.True);
            Assert.That(transform.TryProject(new Simulation.Ui.Viewport.ViewportPoint(row.World.XMax, row.World.YMin), out var b), Is.True);
            Assert.That(row.Screen, Is.EqualTo(new Rect(a.X, a.Y, b.X - a.X, b.Y - a.Y)));
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateHardLink(string newName, string existingName, IntPtr security);

    [Test]
    [Platform("Win")]
    public void Source_alias_and_cleanup_failure_are_rejected()
    {
        var root = Directory.CreateTempSubdirectory("city-image-alias-").FullName;
        try
        {
            var city = Path.Combine(root, "town.city.json");
            File.WriteAllBytes(city, CityProjectCodec.TryEncode(CityGenerator.TryGenerate(0).Document).Bytes!);
            using var store = new CityCompanionStore(city);
            var alias = Path.Combine(root, "alias.png");
            Assert.That(CreateHardLink(alias, city, IntPtr.Zero), Is.True);
            Assert.Throws<IOException>(() => store.PublishImage(alias, new byte[] { 1 }, () => true));
            File.Delete(alias);
            var failure = Assert.Throws<IOException>(() => store.PublishImage(Path.Combine(root, "map.png"),
                new byte[] { 1 }, () => throw new IOException("original failure"),
                _ => throw new IOException("cleanup failure")));
            Assert.That(failure!.Message, Does.Contain("original failure").And.Contain("cleanup failure"));
            Assert.That(failure.InnerException, Is.TypeOf<AggregateException>());
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [Test]
    [Platform("Win")]
    public void Reparse_destination_is_rejected()
    {
        var root = Directory.CreateTempSubdirectory("city-image-link-").FullName;
        try
        {
            var city = Path.Combine(root, "town.city.json");
            File.WriteAllBytes(city, CityProjectCodec.TryEncode(CityGenerator.TryGenerate(0).Document).Bytes!);
            using var store = new CityCompanionStore(city);
            var link = Path.Combine(root, "link.png");
            try { File.CreateSymbolicLink(link, city); }
            catch (UnauthorizedAccessException) { Assert.Ignore("Symbolic link privilege unavailable."); }
            Assert.Throws<IOException>(() => store.PublishImage(link, new byte[] { 1 }, () => true));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

}
