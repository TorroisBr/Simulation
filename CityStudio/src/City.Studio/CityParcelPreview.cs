using City.Core;

namespace City.Studio;

internal enum CityParcelEdge { Left, Right, Bottom, Top }
internal sealed record CityParcelPreview(CitySnapshot Snapshot, CityLot Lot, CityRect Candidate,
    IReadOnlyList<string> SharedFrontage, IReadOnlyList<string> Crossings,
    IReadOnlyList<string> AffectedBuildings, IReadOnlyList<string> AffectedLots);

internal static class CityParcelPreviewFactory
{
    internal static bool TryCreate(CitySnapshot snapshot, CityLot lot, CityParcelEdge edge, long coordinate,
        out CityParcelPreview? preview)
    {
        preview = null;
        var current = lot.Rect;
        CityRect candidate;
        try
        {
            candidate = edge switch
            {
                CityParcelEdge.Left => new(coordinate, current.YMin, current.XMax, current.YMax),
                CityParcelEdge.Right => new(current.XMin, current.YMin, coordinate, current.YMax),
                CityParcelEdge.Bottom => new(current.XMin, coordinate, current.XMax, current.YMax),
                CityParcelEdge.Top => new(current.XMin, current.YMin, current.XMax, coordinate),
                _ => current
            };
            if (candidate == current || !candidate.TryGetDimensions(out _, out _)) return false;
            var bounds = snapshot.Document.Blocks.Select(x => x.Rect).ToArray();
            if (bounds.Length == 0 || candidate.XMin < bounds.Min(x => x.XMin) || candidate.YMin < bounds.Min(x => x.YMin) ||
                candidate.XMax > bounds.Max(x => x.XMax) || candidate.YMax > bounds.Max(x => x.YMax)) return false;
        }
        catch (OverflowException) { return false; }

        var frontage = new List<string>();
        var crossings = new List<string>();
        if (lot.FrontStreetId is { } streetId)
        {
            var street = snapshot.Document.Streets.FirstOrDefault(x => x.Id == streetId);
            if (street is not null)
            {
                var ends = snapshot.Document.Intersections.Where(x => x.Id == street.FromId || x.Id == street.ToId).ToArray();
                if (ends.Length == 2)
                {
                    var horizontal = ends[0].Y == ends[1].Y;
                    var line = horizontal ? ends[0].Y : ends[0].X;
                    const long roadHalfWidth = 400;
                    var axisMin = horizontal ? Math.Min(ends[0].X, ends[1].X) : Math.Min(ends[0].Y, ends[1].Y);
                    var axisMax = horizontal ? Math.Max(ends[0].X, ends[1].X) : Math.Max(ends[0].Y, ends[1].Y);
                    var candidateTouchesRoadFace = horizontal
                        ? candidate.YMin == line + roadHalfWidth || candidate.YMax == line - roadHalfWidth
                        : candidate.XMin == line + roadHalfWidth || candidate.XMax == line - roadHalfWidth;
                    var overlap = horizontal
                        ? Math.Min(candidate.XMax, axisMax + roadHalfWidth) > Math.Max(candidate.XMin, axisMin - roadHalfWidth)
                        : Math.Min(candidate.YMax, axisMax + roadHalfWidth) > Math.Max(candidate.YMin, axisMin - roadHalfWidth);
                    if (candidateTouchesRoadFace && overlap) frontage.Add(streetId);
                    var crosses = horizontal
                        ? candidate.YMin < line && candidate.YMax > line
                        : candidate.XMin < line && candidate.XMax > line;
                    if (crosses) crossings.Add(streetId);
                }
            }
        }
        var buildings = snapshot.Document.Buildings.Where(x => x.LotId == lot.Id && Intersection(current, x.Rect) != Intersection(candidate, x.Rect)).Select(x => x.Id!).ToArray();
        var lots = snapshot.Document.Lots.Where(x => x.Id != lot.Id && (PositiveOverlap(current, x.Rect) != PositiveOverlap(candidate, x.Rect) || PositiveOverlap(candidate, x.Rect))).Select(x => x.Id!).ToArray();
        preview = new(snapshot, lot, candidate, frontage, crossings, buildings, lots);
        return true;
    }

    private static CityRect? Intersection(CityRect a, CityRect b)
    {
        var xMin = Math.Max(a.XMin, b.XMin);
        var yMin = Math.Max(a.YMin, b.YMin);
        var xMax = Math.Min(a.XMax, b.XMax);
        var yMax = Math.Min(a.YMax, b.YMax);
        return xMin < xMax && yMin < yMax ? new CityRect(xMin, yMin, xMax, yMax) : null;
    }

    private static bool Intersects(CityRect a, CityRect b) => a.XMin < b.XMax && b.XMin < a.XMax && a.YMin < b.YMax && b.YMin < a.YMax;
    private static bool PositiveOverlap(CityRect a, CityRect b) => Intersects(a, b);
}
