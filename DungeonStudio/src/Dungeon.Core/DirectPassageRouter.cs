namespace Dungeon.Core;

public sealed class DirectPassageRoute
{
    public PolygonCm CorridorPolygon { get; }
    public IReadOnlyList<PointCm> CenterLine { get; }
    public PointCm RoomADoorA { get; }
    public PointCm RoomADoorB { get; }
    public PointCm RoomBDoorA { get; }
    public PointCm RoomBDoorB { get; }
    internal long LengthCm { get; }
    internal int OrientationOrder { get; }
    internal int PortalOrder { get; }

    internal DirectPassageRoute(PolygonCm corridorPolygon, PointCm roomADoorA, PointCm roomADoorB,
        PointCm roomBDoorA, PointCm roomBDoorB, IEnumerable<PointCm> centerLine,
        long lengthCm, int orientationOrder, int portalOrder)
    {
        CorridorPolygon = corridorPolygon; RoomADoorA = roomADoorA; RoomADoorB = roomADoorB;
        RoomBDoorA = roomBDoorA; RoomBDoorB = roomBDoorB;
        CenterLine = Array.AsReadOnly(centerLine.ToArray()); LengthCm = lengthCm;
        OrientationOrder = orientationOrder; PortalOrder = portalOrder;
    }
}

public static class DirectPassageRouter
{
    private const int PortalSearchStepCm = 25;
    private const int MaximumPortalCandidatesPerEdgePair = 24;
    private const int MaximumCandidates = 512;

    public static IReadOnlyList<DirectPassageRoute> FindCandidates(RoomModel roomA, RoomModel roomB)
    {
        var routes = new List<DirectPassageRoute>();
        AddVerticalRoutes(roomA, roomB, routes);
        AddHorizontalRoutes(roomA, roomB, routes);
        return routes
            .GroupBy(RouteKey, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderBy(route => route.LengthCm)
            .ThenBy(route => route.OrientationOrder)
            .ThenBy(route => route.PortalOrder)
            .ThenBy(route => route.CorridorPolygon.Vertices[0].X)
            .ThenBy(route => route.CorridorPolygon.Vertices[0].Y)
            .Take(MaximumCandidates)
            .ToArray();
    }

    private static void AddVerticalRoutes(RoomModel roomA, RoomModel roomB, List<DirectPassageRoute> output)
    {
        foreach (var edgeA in Edges(roomA.Polygon).Where(edge => edge.A.X == edge.B.X))
        foreach (var edgeB in Edges(roomB.Polygon).Where(edge => edge.A.X == edge.B.X))
        {
            var aIsLeft = edgeA.A.X < edgeB.A.X;
            var left = aIsLeft ? edgeA : edgeB;
            var right = aIsLeft ? edgeB : edgeA;
            var gap = (long)right.A.X - left.A.X;
            if (gap <= 0) continue;

            var usableLow = Math.Max(Math.Min(left.A.Y, left.B.Y), Math.Min(right.A.Y, right.B.Y)) + 1L;
            var usableHigh = Math.Min(Math.Max(left.A.Y, left.B.Y), Math.Max(right.A.Y, right.B.Y)) - 1L;
            if (usableHigh - usableLow < DocumentLimits.MinimumPassageWidthCm) continue;
            foreach (var portal in PortalStarts(usableLow, usableHigh))
            {
                var y0 = portal.Start;
                var y1 = y0 + DocumentLimits.MinimumPassageWidthCm;
                var leftDoorA = new PointCm(left.A.X, checked((int)y0));
                var leftDoorB = new PointCm(left.A.X, checked((int)y1));
                var rightDoorA = new PointCm(right.A.X, checked((int)y0));
                var rightDoorB = new PointCm(right.A.X, checked((int)y1));
                var polygon = PolygonGeometry.Normalize(new[]
                {
                    new PointCm(left.A.X, checked((int)y0)), new PointCm(right.A.X, checked((int)y0)),
                    new PointCm(right.A.X, checked((int)y1)), new PointCm(left.A.X, checked((int)y1))
                });
                output.Add(new DirectPassageRoute(polygon,
                    aIsLeft ? leftDoorA : rightDoorA, aIsLeft ? leftDoorB : rightDoorB,
                    aIsLeft ? rightDoorA : leftDoorA, aIsLeft ? rightDoorB : leftDoorB,
                    new[] { Midpoint(aIsLeft ? leftDoorA : rightDoorA, aIsLeft ? leftDoorB : rightDoorB),
                        Midpoint(aIsLeft ? rightDoorA : leftDoorA, aIsLeft ? rightDoorB : leftDoorB) },
                    gap, 0, portal.Order));
            }
        }
    }

    private static void AddHorizontalRoutes(RoomModel roomA, RoomModel roomB, List<DirectPassageRoute> output)
    {
        foreach (var edgeA in Edges(roomA.Polygon).Where(edge => edge.A.Y == edge.B.Y))
        foreach (var edgeB in Edges(roomB.Polygon).Where(edge => edge.A.Y == edge.B.Y))
        {
            var aIsBelow = edgeA.A.Y < edgeB.A.Y;
            var below = aIsBelow ? edgeA : edgeB;
            var above = aIsBelow ? edgeB : edgeA;
            var gap = (long)above.A.Y - below.A.Y;
            if (gap <= 0) continue;

            var usableLow = Math.Max(Math.Min(below.A.X, below.B.X), Math.Min(above.A.X, above.B.X)) + 1L;
            var usableHigh = Math.Min(Math.Max(below.A.X, below.B.X), Math.Max(above.A.X, above.B.X)) - 1L;
            if (usableHigh - usableLow < DocumentLimits.MinimumPassageWidthCm) continue;
            foreach (var portal in PortalStarts(usableLow, usableHigh))
            {
                var x0 = portal.Start;
                var x1 = x0 + DocumentLimits.MinimumPassageWidthCm;
                var belowDoorA = new PointCm(checked((int)x0), below.A.Y);
                var belowDoorB = new PointCm(checked((int)x1), below.A.Y);
                var aboveDoorA = new PointCm(checked((int)x0), above.A.Y);
                var aboveDoorB = new PointCm(checked((int)x1), above.A.Y);
                var polygon = PolygonGeometry.Normalize(new[]
                {
                    new PointCm(checked((int)x0), below.A.Y), new PointCm(checked((int)x1), below.A.Y),
                    new PointCm(checked((int)x1), above.A.Y), new PointCm(checked((int)x0), above.A.Y)
                });
                output.Add(new DirectPassageRoute(polygon,
                    aIsBelow ? belowDoorA : aboveDoorA, aIsBelow ? belowDoorB : aboveDoorB,
                    aIsBelow ? aboveDoorA : belowDoorA, aIsBelow ? aboveDoorB : belowDoorB,
                    new[] { Midpoint(aIsBelow ? belowDoorA : aboveDoorA, aIsBelow ? belowDoorB : aboveDoorB),
                        Midpoint(aIsBelow ? aboveDoorA : belowDoorA, aIsBelow ? aboveDoorB : belowDoorB) },
                    gap, 1, portal.Order));
            }
        }
    }

    private static IReadOnlyList<(long Start, int Order)> PortalStarts(long usableLow, long usableHigh)
    {
        var maximumStart = usableHigh - DocumentLimits.MinimumPassageWidthCm;
        if (maximumStart < usableLow) return Array.Empty<(long, int)>();
        var center = Math.Clamp(usableLow + (maximumStart - usableLow) / 2, usableLow, maximumStart);
        var seen = new HashSet<long>();
        var starts = new List<long>();
        void Add(long value)
        {
            if (starts.Count < MaximumPortalCandidatesPerEdgePair && seen.Add(value)) starts.Add(value);
        }
        Add(center);

        for (long offset = PortalSearchStepCm; starts.Count < MaximumPortalCandidatesPerEdgePair - 2; offset += PortalSearchStepCm)
        {
            var lower = center - offset;
            var upper = center + offset;
            if (lower >= usableLow) Add(lower);
            if (upper <= maximumStart) Add(upper);
            if (lower < usableLow && upper > maximumStart) break;
        }

        Add(usableLow);
        Add(maximumStart);
        return starts.Select((start, index) => (start, index)).ToArray();
    }

    private static IEnumerable<(PointCm A, PointCm B)> Edges(PolygonCm polygon)
    {
        for (var i = 0; i < polygon.Vertices.Count; i++)
            yield return (polygon.Vertices[i], polygon.Vertices[(i + 1) % polygon.Vertices.Count]);
    }

    private static string RouteKey(DirectPassageRoute route) =>
        string.Join(";", route.CorridorPolygon.Vertices.Select(point => point.X + "," + point.Y)) + "/"
        + route.RoomADoorA.X + "," + route.RoomADoorA.Y + "/" + route.RoomADoorB.X + "," + route.RoomADoorB.Y + "/"
        + route.RoomBDoorA.X + "," + route.RoomBDoorA.Y + "/" + route.RoomBDoorB.X + "," + route.RoomBDoorB.Y;

    private static PointCm Midpoint(PointCm a, PointCm b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);
}
