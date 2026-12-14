namespace Dungeon.Core;

public static class PolygonGeometry
{
    public static PolygonCm Normalize(IEnumerable<PointCm> vertices)
    {
        if (vertices == null) throw new ArgumentNullException(nameof(vertices));
        var points = vertices.ToList();
        if (points.Count > 1 && points[0] == points[^1]) points.RemoveAt(points.Count - 1);
        if (points.Count > DocumentLimits.MaxVerticesPerRing) throw new ArgumentException("Polygon exceeds the vertex limit.", nameof(vertices));
        if (points.Count < 3) throw new ArgumentException("A polygon requires at least three vertices.", nameof(vertices));
        if (points.Distinct().Count() != points.Count) throw new ArgumentException("Polygon vertices must be unique.", nameof(vertices));

        RemoveRedundantCollinearVertices(points);
        if (points.Count < 3) throw new ArgumentException("A polygon requires at least three non-collinear vertices.", nameof(vertices));

        var area = SignedAreaTwice(points);
        if (area == 0) throw new ArgumentException("Polygon area must be non-zero.", nameof(vertices));
        if (area < 0) points.Reverse();

        var first = 0;
        for (var i = 1; i < points.Count; i++)
            if (points[i].CompareTo(points[first]) < 0) first = i;
        var canonical = new PointCm[points.Count];
        for (var i = 0; i < points.Count; i++) canonical[i] = points[(first + i) % points.Count];
        return new PolygonCm(canonical);
    }

    public static bool IsCanonical(PolygonCm polygon)
    {
        if (polygon == null) return false;
        try { return polygon.Vertices.SequenceEqual(Normalize(polygon.Vertices).Vertices); }
        catch (ArgumentException) { return false; }
        catch (OverflowException) { return false; }
    }

    public static bool IsSimple(PolygonCm polygon)
    {
        if (polygon == null || polygon.Vertices.Count < 3 || polygon.Vertices.Count > DocumentLimits.MaxVerticesPerRing)
            return false;
        var points = polygon.Vertices;
        if (points.Distinct().Count() != points.Count || points.Any(point => !WithinBounds(point))) return false;
        if (SignedAreaTwice(points) == 0) return false;

        for (var i = 0; i < points.Count; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Count];
            if (a == b) return false;
            var c = points[(i + 2) % points.Count];
            if (Cross(a, b, c) == 0 && !IsBetween(b, a, c)) return false;
        }

        for (var i = 0; i < points.Count; i++)
        for (var j = i + 1; j < points.Count; j++)
        {
            if (j == i + 1 || (i == 0 && j == points.Count - 1)) continue;
            if (SegmentsIntersect(points[i], points[(i + 1) % points.Count], points[j], points[(j + 1) % points.Count]))
                return false;
        }
        return true;
    }

    public static long SignedAreaTwice(IReadOnlyList<PointCm> points)
    {
        long sum = 0;
        for (var i = 0; i < points.Count; i++)
        {
            var current = points[i];
            var next = points[(i + 1) % points.Count];
            sum = checked(sum + checked((long)current.X * next.Y - (long)next.X * current.Y));
        }
        return sum;
    }

    public static long Cross(PointCm a, PointCm b, PointCm c)
    {
        var abX = (long)b.X - a.X;
        var abY = (long)b.Y - a.Y;
        var acX = (long)c.X - a.X;
        var acY = (long)c.Y - a.Y;
        return checked(checked(abX * acY) - checked(abY * acX));
    }

    public static bool SegmentsIntersect(PointCm a, PointCm b, PointCm c, PointCm d)
    {
        var abC = Cross(a, b, c);
        var abD = Cross(a, b, d);
        var cdA = Cross(c, d, a);
        var cdB = Cross(c, d, b);
        if ((abC > 0 && abD < 0 || abC < 0 && abD > 0)
            && (cdA > 0 && cdB < 0 || cdA < 0 && cdB > 0)) return true;
        return abC == 0 && OnSegment(a, b, c)
            || abD == 0 && OnSegment(a, b, d)
            || cdA == 0 && OnSegment(c, d, a)
            || cdB == 0 && OnSegment(c, d, b);
    }

    public static bool OnSegment(PointCm a, PointCm b, PointCm point) =>
        Cross(a, b, point) == 0
        && point.X >= Math.Min(a.X, b.X) && point.X <= Math.Max(a.X, b.X)
        && point.Y >= Math.Min(a.Y, b.Y) && point.Y <= Math.Max(a.Y, b.Y);

    public static bool IsStrictSubsegmentOfBoundary(PolygonCm polygon, PointCm a, PointCm b)
        => IsSubsegmentOfBoundary(polygon, a, b, strict: true);

    public static bool IsSubsegmentOfBoundary(PolygonCm polygon, PointCm a, PointCm b, bool strict = false)
    {
        if (a == b) return false;
        for (var i = 0; i < polygon.Vertices.Count; i++)
        {
            var start = polygon.Vertices[i];
            var end = polygon.Vertices[(i + 1) % polygon.Vertices.Count];
            if (Cross(start, end, a) != 0 || Cross(start, end, b) != 0) continue;
            if (!OnSegment(start, end, a) || !OnSegment(start, end, b)) continue;
            if (strict && (a == start || a == end || b == start || b == end)) continue;
            return true;
        }
        return false;
    }

    public static int PointLocation(PolygonCm polygon, PointCm point)
    {
        var inside = false;
        for (var i = 0; i < polygon.Vertices.Count; i++)
        {
            var a = polygon.Vertices[i];
            var b = polygon.Vertices[(i + 1) % polygon.Vertices.Count];
            if (OnSegment(a, b, point)) return 0;
            if ((a.Y > point.Y) == (b.Y > point.Y)) continue;
            var dy = (long)b.Y - a.Y;
            var left = checked(((long)point.X - a.X) * dy);
            var right = checked(((long)b.X - a.X) * ((long)point.Y - a.Y));
            var crossesRight = dy > 0 ? left < right : left > right;
            if (crossesRight) inside = !inside;
        }
        return inside ? 1 : -1;
    }

    public static bool ContainsPoint(PolygonCm polygon, double x, double y)
    {
        var inside = false;
        for (int i = 0, j = polygon.Vertices.Count - 1; i < polygon.Vertices.Count; j = i++)
        {
            var a = polygon.Vertices[j];
            var b = polygon.Vertices[i];
            var dx = (double)b.X - a.X;
            var dy = (double)b.Y - a.Y;
            var cross = (x - a.X) * dy - (y - a.Y) * dx;
            var scale = Math.Max(1.0, Math.Abs(dx) + Math.Abs(dy));
            if (Math.Abs(cross) <= scale * 1e-7
                && x >= Math.Min(a.X, b.X) - 1e-7 && x <= Math.Max(a.X, b.X) + 1e-7
                && y >= Math.Min(a.Y, b.Y) - 1e-7 && y <= Math.Max(a.Y, b.Y) + 1e-7) return true;
            if ((a.Y > y) != (b.Y > y) && x < dx * (y - a.Y) / dy + a.X) inside = !inside;
        }
        return inside;
    }

    public static bool PolygonsTouchOrOverlap(PolygonCm left, PolygonCm right)
    {
        for (var i = 0; i < left.Vertices.Count; i++)
        for (var j = 0; j < right.Vertices.Count; j++)
            if (SegmentsIntersect(left.Vertices[i], left.Vertices[(i + 1) % left.Vertices.Count],
                right.Vertices[j], right.Vertices[(j + 1) % right.Vertices.Count])) return true;
        return PointLocation(left, right.Vertices[0]) >= 0 || PointLocation(right, left.Vertices[0]) >= 0;
    }

    public static bool DoorSegmentMatchesBoundaryPair(PolygonCm room, PolygonCm corridor, PointCm a, PointCm b)
    {
        if (!IsStrictSubsegmentOfBoundary(room, a, b) || !IsSubsegmentOfBoundary(corridor, a, b)) return false;
        var dx = (long)b.X - a.X;
        var dy = (long)b.Y - a.Y;
        var lengthSquared = checked(checked(dx * dx) + checked(dy * dy));
        return lengthSquared >= (long)DocumentLimits.MinimumPassageWidthCm * DocumentLimits.MinimumPassageWidthCm;
    }

    public static bool PolygonIntersectionsStayWithinSegment(PolygonCm left, PolygonCm right, PointCm portalA, PointCm portalB)
    {
        for (var i = 0; i < left.Vertices.Count; i++)
        for (var j = 0; j < right.Vertices.Count; j++)
        {
            var a = left.Vertices[i];
            var b = left.Vertices[(i + 1) % left.Vertices.Count];
            var c = right.Vertices[j];
            var d = right.Vertices[(j + 1) % right.Vertices.Count];
            if (!SegmentsIntersect(a, b, c, d)) continue;
            if (Cross(a, b, c) == 0 && Cross(a, b, d) == 0)
            {
                foreach (var point in new[] { a, b, c, d })
                    if (OnSegment(a, b, point) && OnSegment(c, d, point) && !OnSegment(portalA, portalB, point))
                        return false;
            }
            else
            {
                var intersectionIsPortalEndpoint =
                    OnSegment(a, b, portalA) && OnSegment(c, d, portalA)
                    || OnSegment(a, b, portalB) && OnSegment(c, d, portalB);
                if (!intersectionIsPortalEndpoint) return false;
            }
        }

        return PointLocation(left, right.Vertices[0]) <= 0 && PointLocation(right, left.Vertices[0]) <= 0;
    }

    public static bool WithinBounds(PointCm point) =>
        Math.Abs((long)point.X) <= DocumentLimits.MaxCoordinateCm
        && Math.Abs((long)point.Y) <= DocumentLimits.MaxCoordinateCm;

    private static bool IsBetween(PointCm value, PointCm first, PointCm second) =>
        value.X >= Math.Min(first.X, second.X) && value.X <= Math.Max(first.X, second.X)
        && value.Y >= Math.Min(first.Y, second.Y) && value.Y <= Math.Max(first.Y, second.Y);

    private static void RemoveRedundantCollinearVertices(List<PointCm> points)
    {
        var changed = true;
        while (changed && points.Count >= 3)
        {
            changed = false;
            for (var i = 0; i < points.Count; i++)
            {
                var previous = points[(i + points.Count - 1) % points.Count];
                var current = points[i];
                var next = points[(i + 1) % points.Count];
                if (Cross(previous, current, next) != 0 || !IsBetween(current, previous, next)) continue;
                points.RemoveAt(i);
                changed = true;
                break;
            }
        }
    }
}
