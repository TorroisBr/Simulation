using City.Core;
using Simulation.Ui.Viewport;

namespace City.Studio;

public static class CityViewport
{
    public static bool TryFit(CityDocument document, double width, double height, out ViewportTransform transform)
    {
        transform = default;
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return false;

        var minimumX = 0d;
        var minimumY = 0d;
        var maximumX = document.Intersections.Max(item => item.X) + 400d;
        var maximumY = document.Intersections.Max(item => item.Y) + 400d;
        var spanX = maximumX - minimumX;
        var spanY = maximumY - minimumY;
        if (!double.IsFinite(spanX) || !double.IsFinite(spanY) || spanX <= 0 || spanY <= 0) return false;

        var paddingX = Math.Min(24d, width / 4d);
        var paddingY = Math.Min(24d, height / 4d);
        var availableWidth = width - 2d * paddingX;
        var availableHeight = height - 2d * paddingY;
        var scale = Math.Min(0.5d, Math.Min(availableWidth / spanX, availableHeight / spanY));
        if (!double.IsFinite(scale) || scale <= 0) return false;

        transform = new ViewportTransform(
            new ViewportPoint((minimumX + maximumX) / 2d, (minimumY + maximumY) / 2d),
            new ViewportPoint(width / 2d, height / 2d),
            new ViewportPoint(0, 0),
            scale,
            ViewportYDirection.Up);
        return transform.TryProject(new ViewportPoint(minimumX, minimumY), out _) &&
               transform.TryProject(new ViewportPoint(maximumX, maximumY), out _);
    }

    public static bool TryZoom(ViewportTransform current, double wheelSteps, ViewportPoint pointer, out ViewportTransform updated)
    {
        updated = current;
        if (!double.IsFinite(wheelSteps) || !double.IsFinite(current.Scale)) return false;
        var requested = current.Scale * Math.Pow(1.12d, wheelSteps);
        if (!double.IsFinite(requested)) requested = wheelSteps > 0 ? 0.8d : 1e-9d;
        var clamped = Math.Clamp(requested, 1e-9d, 0.8d);
        if (!current.TryReanchor(clamped, pointer, out var anchored)) return false;
        updated = anchored;
        return true;
    }

    public static bool TryPan(ViewportTransform current, double deltaX, double deltaY, out ViewportTransform updated)
    {
        updated = current;
        if (!double.IsFinite(deltaX) || !double.IsFinite(deltaY)) return false;
        var pan = new ViewportPoint(current.Pan.X + deltaX, current.Pan.Y + deltaY);
        var candidate = current with { Pan = pan };
        if (!candidate.TryProject(candidate.LocalOrigin, out _)) return false;
        updated = candidate;
        return true;
    }
}
