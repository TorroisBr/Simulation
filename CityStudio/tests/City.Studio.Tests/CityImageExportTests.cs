using Avalonia;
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
            var png = CityImageExport.Render(snapshot, transform, new Size(1000, 700), dpi, CityMapLayers.All);
            int Width(int offset) => System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset, 4));
            Assert.That(Width(16), Is.EqualTo((int)(1000 * dpi)));
            Assert.That(Width(20), Is.EqualTo((int)(776 * dpi)));
        }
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
}
