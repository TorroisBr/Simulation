using City.Core;
using Simulation.Ui.Viewport;

namespace City.Studio;

public static class CityViewport
{
    private const double RevealInset = 24d;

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

    public static bool TryReveal(
        CitySnapshot snapshot,
        CitySelectionItem target,
        ViewportTransform current,
        double width,
        double height,
        out ViewportTransform updated)
    {
        updated = current;
        if (!ReferenceEquals(snapshot, target.Snapshot) ||
            !double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0 ||
            !TryGetBounds(snapshot, target, out var bounds))
            return false;

        if (!current.TryProject(new ViewportPoint(bounds.XMin, bounds.YMax), out var first) ||
            !current.TryProject(new ViewportPoint(bounds.XMax, bounds.YMin), out var second))
            return false;

        var left = Math.Min(first.X, second.X);
        var right = Math.Max(first.X, second.X);
        var top = Math.Min(first.Y, second.Y);
        var bottom = Math.Max(first.Y, second.Y);
        var projectedWidth = right - left;
        var projectedHeight = bottom - top;
        if (!double.IsFinite(left) || !double.IsFinite(right) || !double.IsFinite(top) || !double.IsFinite(bottom) ||
            !double.IsFinite(projectedWidth) || !double.IsFinite(projectedHeight) || projectedWidth <= 0 || projectedHeight <= 0)
            return false;

        var paddingX = Math.Min(RevealInset, width / 4d);
        var paddingY = Math.Min(RevealInset, height / 4d);
        var availableWidth = width - paddingX * 2d;
        var availableHeight = height - paddingY * 2d;
        double deltaX;
        double deltaY;
        if (projectedWidth > availableWidth || projectedHeight > availableHeight)
        {
            deltaX = width / 2d - (left + right) / 2d;
            deltaY = height / 2d - (top + bottom) / 2d;
        }
        else
        {
            deltaX = left < paddingX ? paddingX - left : right > width - paddingX ? width - paddingX - right : 0d;
            deltaY = top < paddingY ? paddingY - top : bottom > height - paddingY ? height - paddingY - bottom : 0d;
        }

        return TryPan(current, deltaX, deltaY, out updated);
    }

    private static bool TryGetBounds(CitySnapshot snapshot, CitySelectionItem target, out CityRect bounds)
    {
        bounds = default;
        var document = snapshot.Document;
        switch (target.Kind)
        {
            case CityEntityKind.Building:
            {
                var item = document.Buildings.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, target.Id));
                if (item is null) return false;
                bounds = item.Rect;
                break;
            }
            case CityEntityKind.Lot:
            {
                var item = document.Lots.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, target.Id));
                if (item is null) return false;
                bounds = item.Rect;
                break;
            }
            case CityEntityKind.Block:
            {
                var item = document.Blocks.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, target.Id));
                if (item is null) return false;
                bounds = item.Rect;
                break;
            }
            case CityEntityKind.Street:
            {
                var street = document.Streets.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, target.Id));
                if (street is null || street.FromId is null || street.ToId is null) return false;
                var from = document.Intersections.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, street.FromId));
                var to = document.Intersections.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, street.ToId));
                if (from is null || to is null) return false;
                try
                {
                    bounds = CitySelection.GetStreetSurface(street, from, to);
                }
                catch (OverflowException)
                {
                    return false;
                }
                break;
            }
            case CityEntityKind.Intersection:
            {
                var item = document.Intersections.FirstOrDefault(value => StringComparer.Ordinal.Equals(value.Id, target.Id));
                if (item is null) return false;
                try
                {
                    bounds = new CityRect(checked(item.X - 400), checked(item.Y - 400), checked(item.X + 400), checked(item.Y + 400));
                }
                catch (OverflowException)
                {
                    return false;
                }
                break;
            }
            default:
                return false;
        }

        return bounds.TryGetDimensions(out _, out _);
    }
}
