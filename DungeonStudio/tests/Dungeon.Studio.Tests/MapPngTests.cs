using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture]
public sealed class MapPngTests
{
    [Test]
    public void PublicationNeverOverwritesAndCleansOwnedTemporaryFile()
    {
        if (!OperatingSystem.IsWindows()) Assert.Ignore("Windows publication contract.");
        using var temp = new TempDirectory();
        var success = Path.Combine(temp.Path, "success.png");
        PngPublication.WriteNew(success, stream => stream.WriteByte(9));
        Assert.That(File.ReadAllBytes(success), Is.EqualTo(new byte[] { 9 }));
        var path = Path.Combine(temp.Path, "map.png");
        Assert.Throws<IOException>(() => PngPublication.WriteNew(path, stream =>
        {
            stream.WriteByte(42);
            File.WriteAllBytes(path, new byte[] { 7 });
        }));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 7 }));
        Assert.That(Directory.GetFiles(temp.Path, "*.tmp"), Is.Empty);
        Assert.Throws<IOException>(() => PngPublication.WriteNew(path, stream => stream.WriteByte(42)));
        Assert.That(File.ReadAllBytes(path), Is.EqualTo(new byte[] { 7 }));
        Assert.Throws<InvalidOperationException>(() => PngPublication.WriteNew(
            Path.Combine(temp.Path, "failed.png"), _ => throw new InvalidOperationException("encode failed")));
        Assert.That(Directory.GetFiles(temp.Path, "*.tmp"), Is.Empty);
    }

    [Test]
    public void CleanupFailurePreservesPrimaryError()
    {
        if (!OperatingSystem.IsWindows()) Assert.Ignore("Windows publication contract.");
        using var temp = new TempDirectory();
        var ex = Assert.Throws<InvalidOperationException>(() => PngPublication.WriteNew(
            Path.Combine(temp.Path, "failed.png"), _ => throw new InvalidOperationException("primary"),
            () => throw new IOException("cleanup diagnostic")));
        Assert.That(ex!.Message, Is.EqualTo("primary"));
        Assert.That(ex.Data["TemporaryCleanupError"], Is.EqualTo("cleanup diagnostic"));
        Assert.That(Directory.GetFiles(temp.Path), Is.Empty);
    }

    [Test]
    public void ReparseAncestorIsRejected()
    {
        if (!OperatingSystem.IsWindows()) Assert.Ignore("Windows publication contract.");
        using var temp = new TempDirectory();
        var real = Path.Combine(temp.Path, "real");
        Directory.CreateDirectory(real);
        var link = Path.Combine(temp.Path, "link");
        CreateJunction(link, real);
        try
        {
            Assert.Throws<IOException>(() => PngPublication.WriteNew(Path.Combine(link, "map.png"), s => s.WriteByte(1)));
            Assert.That(Directory.GetFiles(real), Is.Empty);
        }
        finally { Directory.Delete(link); }
    }

    [Test]
    public void ExistingHardLinkCannotBeOverwritten()
    {
        if (!OperatingSystem.IsWindows()) Assert.Ignore("Windows publication contract.");
        using var temp = new TempDirectory();
        var source = Path.Combine(temp.Path, "source.dungeon.json");
        var alias = Path.Combine(temp.Path, "alias.png");
        File.WriteAllText(source, "original");
        if (!CreateHardLink(alias, source, IntPtr.Zero)) Assert.Ignore("Hard links unavailable.");
        Assert.Throws<IOException>(() => PngPublication.WriteNew(alias, s => s.WriteByte(1)));
        Assert.That(File.ReadAllText(source), Is.EqualTo("original"));
        Assert.That(File.ReadAllText(alias), Is.EqualTo("original"));
    }

    private static void CreateJunction(string link, string target)
    {
        Directory.CreateDirectory(link);
        using var handle = OpenDirectoryForJunction(link, 0x40000000, 3, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
        if (handle.IsInvalid) throw new IOException("Cannot open junction directory.");
        var substitute = System.Text.Encoding.Unicode.GetBytes(@"\??\" + target);
        var print = System.Text.Encoding.Unicode.GetBytes(target);
        using var buffer = new MemoryStream();
        using (var writer = new BinaryWriter(buffer, System.Text.Encoding.Unicode, true))
        {
            writer.Write(0xA0000003u);
            writer.Write((ushort)(8 + substitute.Length + 2 + print.Length + 2));
            writer.Write((ushort)0);
            writer.Write((ushort)0);
            writer.Write((ushort)substitute.Length);
            writer.Write((ushort)(substitute.Length + 2));
            writer.Write((ushort)print.Length);
            writer.Write(substitute); writer.Write((ushort)0);
            writer.Write(print); writer.Write((ushort)0);
        }
        var data = buffer.ToArray();
        if (!DeviceIoControl(handle, 0x000900A4, data, data.Length, IntPtr.Zero, 0, out _, IntPtr.Zero))
            throw new IOException("Cannot create test junction.", new System.ComponentModel.Win32Exception());
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "CreateFileW",
        CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    private static extern Microsoft.Win32.SafeHandles.SafeFileHandle OpenDirectoryForJunction(
        string path, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(Microsoft.Win32.SafeHandles.SafeFileHandle handle, uint code,
        byte[] input, int inputSize, IntPtr output, int outputSize, out int returned, IntPtr overlapped);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "CreateHardLinkW",
        CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool CreateHardLink(string link, string existing, IntPtr security);
    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task ExportRendersPngWithoutChangingDocumentOrRoute()
    {
        var codec = new ProjectJsonCodec();
        var source = new StudioProjectService(codec).Generate(42, TestSupport.LoadPack()).Value!;
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "source.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(source));
        var vm = TestSupport.CreateViewModel();
        await vm.OpenPathAsync(path);
        var window = new MainWindow(Array.Empty<string>(), vm);
        window.Show();
        try
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var edge = source.Connections[0];
            window.Canvas.SetRouteConnections(new[] { edge.Id });
            vm.SelectRoom(edge.FromRoomId);
            var before = codec.WriteForEditor(vm.Document!);
            using var bitmap = window.Canvas.RenderMapPng(source.Floors[0].Label, "Validated", 1.5);
            using var bytes = new MemoryStream();
            Assert.That(bitmap.PixelSize.Width, Is.EqualTo((int)Math.Ceiling(window.Canvas.Bounds.Width * 1.5)));
            Assert.That(bitmap.PixelSize.Height, Is.EqualTo((int)Math.Ceiling((window.Canvas.Bounds.Height + 36) * 1.5)));
            bitmap.Save(bytes, new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
            using var decoded = SkiaSharp.SKBitmap.Decode(bytes.ToArray());
            Assert.That(decoded, Is.Not.Null);
            Assert.That(decoded!.GetPixel(1, decoded.Height - 4), Is.EqualTo(new SkiaSharp.SKColor(255, 250, 240)));
            Assert.That(bytes.ToArray().Take(8), Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            Assert.That(codec.WriteForEditor(vm.Document!), Is.EqualTo(before));
            Assert.That(vm.IsDirty, Is.False);
            Assert.That(window.Canvas.RouteConnections, Does.Contain(edge.Id));
            Assert.Throws<InvalidOperationException>(() => window.Canvas.RenderMapPng("Floor", "Draft", 100));
        }
        finally { window.Close(); }
    }
}
