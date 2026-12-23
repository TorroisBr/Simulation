using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using City.ProjectFiles;
using Simulation.Ui.Viewport;
using System.Globalization;

namespace City.Studio;

[Flags]
internal enum CityMapLayers { Blocks = 1, Lots = 2, Streets = 4, Buildings = 8, All = 15 }

internal static class CityImageExport
{
    internal static byte[] Render(CitySnapshot snapshot, ViewportTransform transform, Size logical,
        double dpiScale, CityMapLayers layers)
    {
        if (!double.IsFinite(dpiScale) || dpiScale <= 0 || !double.IsFinite(logical.Width) ||
            !double.IsFinite(logical.Height) || logical.Width <= 0 || logical.Height <= 0)
            throw new ArgumentException("Invalid map dimensions.");
        var w = Math.Ceiling(logical.Width * dpiScale);
        var h = Math.Ceiling(logical.Height * dpiScale);
        var legend = Math.Ceiling(76 * dpiScale);
        if (w > 8192 || h + legend > 8192 || w * (h + legend) > 33554432)
            throw new ArgumentException("The image exceeds the export size limit.");
        using var bitmap = new RenderTargetBitmap(new PixelSize((int)w, (int)(h + legend)), new Vector(96, 96));
        using (var dc = bitmap.CreateDrawingContext())
        {
            dc.FillRectangle(Brushes.White, new Rect(0, 0, w, h + legend));
            using (dc.PushTransform(Matrix.CreateScale(dpiScale, dpiScale)))
            using (dc.PushClip(new Rect(logical)))
            {
                dc.FillRectangle(new SolidColorBrush(Color.Parse("#F5F6F7")), new Rect(logical));
                CityCanvas.DrawScene(dc, snapshot.Document, transform, null, layers);
            }
            var lines = BuildLegend(snapshot, transform, dpiScale, layers);
            for (int i = 0; i < lines.Length; i++)
            {
                var text = new FormattedText(lines[i], CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Arial"), 12 * dpiScale, Brushes.Black);
                if (text.Width > w - 8) throw new ArgumentException("The canvas is too narrow for the legend.");
                dc.DrawText(text, new Point(4, h + (4 + 20 * i) * dpiScale));
            }
        }
        using var stream = new MemoryStream();
        bitmap.Save(stream, PngBitmapEncoderOptions.Default);
        return stream.ToArray();
    }
    internal static string[] BuildLegend(CitySnapshot snapshot, ViewportTransform transform, double dpiScale, CityMapLayers layers)
    {
        var origin = snapshot.Document.Origin!;
        return new[] {
            $"City {snapshot.Document.DocumentId} | seed {origin.Seed} | {origin.GeneratorId} v{origin.GeneratorVersion}",
            $"{1 / (transform.Scale * dpiScale):G8} cm/pixel | {layers}",
            $"SHA-256 {snapshot.ResultSha256}"
        };
    }

}
