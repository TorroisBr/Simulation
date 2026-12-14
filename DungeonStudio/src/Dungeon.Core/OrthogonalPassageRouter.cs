namespace Dungeon.Core;

/// <summary>
/// Produces bounded, deterministic orthogonal corridor polygons when the straight passage router
/// cannot find a clear, axis-aligned connection. Every returned route is still checked by the full
/// document validator before an editor command can commit it.
/// </summary>
public static class OrthogonalPassageRouter
{
    private const int CorridorWidthCm = DocumentLimits.MinimumPassageWidthCm;
    private const int HalfWidthCm = CorridorWidthCm / 2;
    private const int ClearanceCm = HalfWidthCm + 2;
    private const int PortalOffsetCm = 100;
    private const int MaximumPortalsPerRoom = 24;
    private const int MaximumObstacles = 256;
    private const int MaximumGraphNodes = 40_000;
    private const int MaximumPathSegments = 80;
    private const int MaximumGridCells = 65_536;
    private const int MaximumRoutes = 128;

    private readonly struct Box : IEquatable<Box>
    {
        public int MinX { get; }
        public int MinY { get; }
        public int MaxX { get; }
        public int MaxY { get; }
        public Box(int minX, int minY, int maxX, int maxY)
        { MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
        public bool ContainsStrict(PointCm point) => point.X > MinX && point.X < MaxX && point.Y > MinY && point.Y < MaxY;
        public bool Equals(Box other) => MinX == other.MinX && MinY == other.MinY && MaxX == other.MaxX && MaxY == other.MaxY;
        public override bool Equals(object? obj) => obj is Box other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(MinX, MinY, MaxX, MaxY);
    }

    private sealed class Portal
    {
        public PointCm A { get; }
        public PointCm B { get; }
        public PointCm Center { get; }
        public PointCm ClearancePoint { get; }
        public int Order { get; }
        public Portal(PointCm a, PointCm b, PointCm center, PointCm clearancePoint, int order)
        { A = a; B = b; Center = center; ClearancePoint = clearancePoint; Order = order; }
    }

    public static IReadOnlyList<DirectPassageRoute> FindCandidates(DungeonDocument document, RoomModel roomA,
        RoomModel roomB, ISet<string>? ignoredConnectionIds = null)
    {
        if (roomA.FloorId != roomB.FloorId) return Array.Empty<DirectPassageRoute>();
        var portalsA = FindPortals(roomA);
        var portalsB = FindPortals(roomB);
        if (portalsA.Count == 0 || portalsB.Count == 0) return Array.Empty<DirectPassageRoute>();

        var obstacles = BuildObstacles(document, roomA.FloorId, ignoredConnectionIds);
        if (obstacles.Count > MaximumObstacles) return Array.Empty<DirectPassageRoute>();
        var routes = new List<DirectPassageRoute>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var portalA in portalsA)
        {
            // Build the graph around one source portal at a time. This ensures every target
            // portal receives projection nodes even for dense maps, while keeping the graph
            // bounded and avoiding a quadratic all-portal search.
            var graph = new VisibilityGraph(obstacles,
                new[] { portalA.ClearancePoint }.Concat(portalsB.Select(portal => portal.ClearancePoint)));
            var paths = graph.FindShortestPaths(portalA.ClearancePoint,
                portalsB.Select(portal => portal.ClearancePoint));
            foreach (var portalB in portalsB)
            {
                if (!paths.TryGetValue(portalB.ClearancePoint, out var clearancePath)) continue;
                var centerLine = Simplify(new[] { portalA.Center }.Concat(clearancePath).Append(portalB.Center).ToArray());
                if (centerLine.Count < 2 || centerLine.Count - 1 > MaximumPathSegments || SelfIntersects(centerLine)) continue;
                var polygon = BuildBufferedPolygon(centerLine);
                if (polygon == null || !PolygonGeometry.IsSimple(polygon)) continue;

                var key = RouteKey(polygon, portalA, portalB);
                if (!seen.Add(key)) continue;
                routes.Add(new DirectPassageRoute(polygon, portalA.A, portalA.B, portalB.A, portalB.B, centerLine,
                    PolylineLength(centerLine), 2, portalA.Order * MaximumPortalsPerRoom + portalB.Order));
            }
        }

        return routes.OrderBy(route => route.LengthCm)
            .ThenBy(route => route.PortalOrder)
            .ThenBy(route => route.CorridorPolygon.Vertices[0].X)
            .ThenBy(route => route.CorridorPolygon.Vertices[0].Y)
            .Take(MaximumRoutes)
            .ToArray();
    }

    public static bool TrySnapPortalToWall(RoomModel room, PointCm target, out DoorSegmentGeometry portal, out string error)
    {
        portal = new DoorSegmentGeometry(room.Id, target, target);
        error = string.Empty;
        var candidates = new List<(int EdgeIndex, double DistanceSquared, DoorSegmentGeometry? Portal)>();
        var vertices = room.Polygon.Vertices;
        var halfWidth = DocumentLimits.MinimumPassageWidthCm / 2;
        for (var edgeIndex = 0; edgeIndex < vertices.Count; edgeIndex++)
        {
            var start = vertices[edgeIndex];
            var end = vertices[(edgeIndex + 1) % vertices.Count];
            var edgeX = (double)end.X - start.X;
            var edgeY = (double)end.Y - start.Y;
            var edgeLengthSquared = edgeX * edgeX + edgeY * edgeY;
            var projection = edgeLengthSquared <= 0 ? 0
                : Math.Clamp(((target.X - start.X) * edgeX + (target.Y - start.Y) * edgeY) / edgeLengthSquared, 0, 1);
            var projectedX = start.X + projection * edgeX;
            var projectedY = start.Y + projection * edgeY;
            var deltaX = target.X - projectedX;
            var deltaY = target.Y - projectedY;
            var distanceSquared = deltaX * deltaX + deltaY * deltaY;

            DoorSegmentGeometry? snapped = null;
            if (edgeX == 0 && Math.Abs(edgeY) >= DocumentLimits.MinimumPassageWidthCm + 2L)
            {
                var low = Math.Min(start.Y, end.Y) + 1L + halfWidth;
                var high = Math.Max(start.Y, end.Y) - 1L - halfWidth;
                var center = Math.Clamp((long)target.Y, low, high);
                snapped = new DoorSegmentGeometry(room.Id,
                    new PointCm(start.X, checked((int)(center - halfWidth))),
                    new PointCm(start.X, checked((int)(center + halfWidth))));
            }
            else if (edgeY == 0 && Math.Abs(edgeX) >= DocumentLimits.MinimumPassageWidthCm + 2L)
            {
                var low = Math.Min(start.X, end.X) + 1L + halfWidth;
                var high = Math.Max(start.X, end.X) - 1L - halfWidth;
                var center = Math.Clamp((long)target.X, low, high);
                snapped = new DoorSegmentGeometry(room.Id,
                    new PointCm(checked((int)(center - halfWidth)), start.Y),
                    new PointCm(checked((int)(center + halfWidth)), start.Y));
            }
            candidates.Add((edgeIndex, distanceSquared, snapped));
        }

        var nearest = candidates.OrderBy(candidate => candidate.DistanceSquared).ThenBy(candidate => candidate.EdgeIndex).FirstOrDefault();
        if (nearest.Portal == null)
        {
            error = "The nearest room wall cannot host an axis-aligned 200 cm portal.";
            return false;
        }
        portal = nearest.Portal;
        return true;
    }

    public static IReadOnlyList<DirectPassageRoute> FindRouteBetweenPortals(DungeonDocument document,
        RoomModel roomA, DoorSegmentGeometry doorA, RoomModel roomB, DoorSegmentGeometry doorB,
        ISet<string>? ignoredConnectionIds = null, int additionalClearanceCm = 0)
    {
        if (additionalClearanceCm < 0 || additionalClearanceCm > 500
            || roomA.FloorId != roomB.FloorId
            || !TryCreatePortal(roomA, doorA, out var portalA, additionalClearanceCm)
            || !TryCreatePortal(roomB, doorB, out var portalB, additionalClearanceCm))
            return Array.Empty<DirectPassageRoute>();

        var obstacles = BuildObstacles(document, roomA.FloorId, ignoredConnectionIds, additionalClearanceCm);
        if (obstacles.Count > MaximumObstacles) return Array.Empty<DirectPassageRoute>();
        var graph = new VisibilityGraph(obstacles, new[] { portalA.ClearancePoint, portalB.ClearancePoint });
        var paths = graph.FindShortestPaths(portalA.ClearancePoint, new[] { portalB.ClearancePoint });
        if (!paths.TryGetValue(portalB.ClearancePoint, out var clearancePath)) return Array.Empty<DirectPassageRoute>();

        var centerLine = Simplify(new[] { portalA.Center }.Concat(clearancePath).Append(portalB.Center).ToArray());
        if (centerLine.Count < 2 || centerLine.Count - 1 > MaximumPathSegments || SelfIntersects(centerLine))
            return Array.Empty<DirectPassageRoute>();
        var polygon = BuildBufferedPolygon(centerLine);
        if (polygon == null || !PolygonGeometry.IsSimple(polygon)) return Array.Empty<DirectPassageRoute>();
        return new[] { new DirectPassageRoute(polygon, portalA.A, portalA.B, portalB.A, portalB.B,
            centerLine, PolylineLength(centerLine), 2, portalA.Order * MaximumPortalsPerRoom + portalB.Order) };
    }

    public static bool TryGetPortalClearancePoint(RoomModel room, DoorSegmentGeometry door,
        out PointCm center, out PointCm clearancePoint)
    {
        center = default;
        clearancePoint = default;
        if (!TryCreatePortal(room, door, out var portal)) return false;
        center = portal.Center;
        clearancePoint = portal.ClearancePoint;
        return true;
    }

    private static bool TryCreatePortal(RoomModel room, DoorSegmentGeometry door, out Portal portal,
        int additionalClearanceCm = 0)
    {
        portal = null!;
        if (door.RoomId != room.Id || door.A == door.B) return false;
        var verticalDoor = door.A.X == door.B.X;
        var horizontalDoor = door.A.Y == door.B.Y;
        if (!verticalDoor && !horizontalDoor) return false;
        if (Math.Abs((long)door.A.X - door.B.X) + Math.Abs((long)door.A.Y - door.B.Y)
            < DocumentLimits.MinimumPassageWidthCm) return false;

        var vertices = room.Polygon.Vertices;
        for (var edgeIndex = 0; edgeIndex < vertices.Count; edgeIndex++)
        {
            var start = vertices[edgeIndex];
            var end = vertices[(edgeIndex + 1) % vertices.Count];
            if (!PolygonGeometry.OnSegment(start, end, door.A) || !PolygonGeometry.OnSegment(start, end, door.B)) continue;
            var edgeVertical = start.X == end.X;
            var edgeHorizontal = start.Y == end.Y;
            if (verticalDoor && edgeVertical)
            {
                var center = new PointCm(start.X, checked((int)(((long)door.A.Y + door.B.Y) / 2)));
                var clearance = ClearanceCm + additionalClearanceCm;
                var outside = new PointCm(checked(start.X + (end.Y > start.Y ? clearance : -clearance)), center.Y);
                if (!PolygonGeometry.WithinBounds(outside) || PolygonGeometry.PointLocation(room.Polygon, outside) >= 0) return false;
                portal = new Portal(door.A, door.B, center, outside, edgeIndex);
                return true;
            }
            if (horizontalDoor && edgeHorizontal)
            {
                var center = new PointCm(checked((int)(((long)door.A.X + door.B.X) / 2)), start.Y);
                var clearance = ClearanceCm + additionalClearanceCm;
                var outside = new PointCm(center.X, checked(start.Y + (end.X > start.X ? -clearance : clearance)));
                if (!PolygonGeometry.WithinBounds(outside) || PolygonGeometry.PointLocation(room.Polygon, outside) >= 0) return false;
                portal = new Portal(door.A, door.B, center, outside, edgeIndex);
                return true;
            }
            return false;
        }
        return false;
    }

    private static List<Portal> FindPortals(RoomModel room)
    {
        var result = new List<Portal>();
        var vertices = room.Polygon.Vertices;
        var order = 0;
        for (var edgeIndex = 0; edgeIndex < vertices.Count && result.Count < MaximumPortalsPerRoom; edgeIndex++)
        {
            var start = vertices[edgeIndex];
            var end = vertices[(edgeIndex + 1) % vertices.Count];
            var vertical = start.X == end.X;
            var horizontal = start.Y == end.Y;
            if (!vertical && !horizontal) continue;

            var low = (vertical ? Math.Min(start.Y, end.Y) : Math.Min(start.X, end.X)) + 1L;
            var high = (vertical ? Math.Max(start.Y, end.Y) : Math.Max(start.X, end.X)) - 1L;
            var maxDoorStart = high - CorridorWidthCm;
            if (maxDoorStart < low) continue;
            var centerStart = low + (maxDoorStart - low) / 2;
            var proposed = new[] { centerStart, centerStart - PortalOffsetCm, centerStart + PortalOffsetCm, low, maxDoorStart };
            var seenStarts = new HashSet<long>();
            foreach (var doorStart in proposed)
            {
                if (doorStart < low || doorStart > maxDoorStart || !seenStarts.Add(doorStart)) continue;
                var doorEnd = doorStart + CorridorWidthCm;
                PointCm a;
                PointCm b;
                PointCm center;
                PointCm clearance;
                if (vertical)
                {
                    a = new PointCm(start.X, checked((int)doorStart));
                    b = new PointCm(start.X, checked((int)doorEnd));
                    center = new PointCm(start.X, checked((int)(doorStart + HalfWidthCm)));
                    clearance = new PointCm(checked(start.X + (end.Y > start.Y ? ClearanceCm : -ClearanceCm)), center.Y);
                }
                else
                {
                    a = new PointCm(checked((int)doorStart), start.Y);
                    b = new PointCm(checked((int)doorEnd), start.Y);
                    center = new PointCm(checked((int)(doorStart + HalfWidthCm)), start.Y);
                    clearance = new PointCm(center.X, checked(start.Y + (end.X > start.X ? -ClearanceCm : ClearanceCm)));
                }
                if (!PolygonGeometry.WithinBounds(clearance)) continue;
                result.Add(new Portal(a, b, center, clearance, order++));
                if (result.Count >= MaximumPortalsPerRoom) break;
            }
        }
        return result;
    }

    private static List<Box> BuildObstacles(DungeonDocument document, string floorId,
        ISet<string>? ignoredConnectionIds, int additionalClearanceCm = 0)
    {
        var result = new List<Box>();
        foreach (var room in document.Rooms.Where(room => room.FloorId == floorId))
            AddExpandedBounds(result, room.Polygon, additionalClearanceCm);
        foreach (var corridor in document.Corridors.Where(corridor => corridor.FloorId == floorId
                     && (ignoredConnectionIds == null || !ignoredConnectionIds.Contains(corridor.ConnectionId))))
            AddExpandedBounds(result, corridor.Polygon, additionalClearanceCm);
        return result.Distinct().OrderBy(box => box.MinX).ThenBy(box => box.MinY)
            .ThenBy(box => box.MaxX).ThenBy(box => box.MaxY).ToList();
    }

    private static void AddExpandedBounds(List<Box> obstacles, PolygonCm polygon, int additionalClearanceCm = 0)
    {
        if (polygon.Vertices.Count == 0) return;
        var clearance = ClearanceCm + additionalClearanceCm;
        var minX = polygon.Vertices.Min(point => point.X);
        var minY = polygon.Vertices.Min(point => point.Y);
        var maxX = polygon.Vertices.Max(point => point.X);
        var maxY = polygon.Vertices.Max(point => point.Y);
        obstacles.Add(new Box(minX - clearance, minY - clearance, maxX + clearance, maxY + clearance));
    }

    private static IReadOnlyList<PointCm> Simplify(IReadOnlyList<PointCm> points)
    {
        var result = new List<PointCm>();
        foreach (var point in points)
        {
            if (result.Count > 0 && result[^1] == point) continue;
            while (result.Count >= 2 && PolygonGeometry.Cross(result[^2], result[^1], point) == 0)
                result.RemoveAt(result.Count - 1);
            result.Add(point);
        }
        return result;
    }

    private static bool SelfIntersects(IReadOnlyList<PointCm> points)
    {
        for (var first = 0; first + 1 < points.Count; first++)
        for (var second = first + 2; second + 1 < points.Count; second++)
            if (PolygonGeometry.SegmentsIntersect(points[first], points[first + 1], points[second], points[second + 1])) return true;
        return false;
    }

    internal static PolygonCm? BuildBufferedPolygon(IReadOnlyList<PointCm> centerLine)
    {
        var rectangles = new List<Box>();
        for (var index = 0; index + 1 < centerLine.Count; index++)
        {
            var a = centerLine[index];
            var b = centerLine[index + 1];
            if (a.X == b.X)
                rectangles.Add(new Box(a.X - HalfWidthCm, Math.Min(a.Y, b.Y), a.X + HalfWidthCm, Math.Max(a.Y, b.Y)));
            else if (a.Y == b.Y)
                rectangles.Add(new Box(Math.Min(a.X, b.X), a.Y - HalfWidthCm, Math.Max(a.X, b.X), a.Y + HalfWidthCm));
            else return null;
        }
        if (rectangles.Count == 0) return null;

        var xs = rectangles.SelectMany(rect => new[] { rect.MinX, rect.MaxX }).Distinct().OrderBy(value => value).ToArray();
        var ys = rectangles.SelectMany(rect => new[] { rect.MinY, rect.MaxY }).Distinct().OrderBy(value => value).ToArray();
        if ((long)(xs.Length - 1) * (ys.Length - 1) > MaximumGridCells) return null;
        var xIndex = xs.Select((value, index) => (value, index)).ToDictionary(item => item.value, item => item.index);
        var yIndex = ys.Select((value, index) => (value, index)).ToDictionary(item => item.value, item => item.index);
        var difference = new int[xs.Length, ys.Length];
        foreach (var rectangle in rectangles)
        {
            var x0 = xIndex[rectangle.MinX]; var x1 = xIndex[rectangle.MaxX];
            var y0 = yIndex[rectangle.MinY]; var y1 = yIndex[rectangle.MaxY];
            difference[x0, y0]++;
            difference[x1, y0]--;
            difference[x0, y1]--;
            difference[x1, y1]++;
        }
        var occupied = new bool[xs.Length - 1, ys.Length - 1];
        for (var x = 0; x < xs.Length; x++)
        for (var y = 0; y < ys.Length; y++)
        {
            if (x > 0) difference[x, y] += difference[x - 1, y];
            if (y > 0) difference[x, y] += difference[x, y - 1];
            if (x > 0 && y > 0) difference[x, y] -= difference[x - 1, y - 1];
            if (x < xs.Length - 1 && y < ys.Length - 1) occupied[x, y] = difference[x, y] > 0;
        }

        var outgoing = new Dictionary<PointCm, List<PointCm>>();
        var edgeCount = 0;
        void AddEdge(PointCm from, PointCm to)
        {
            if (!outgoing.TryGetValue(from, out var targets)) outgoing.Add(from, targets = new List<PointCm>());
            targets.Add(to);
            edgeCount++;
        }
        for (var x = 0; x < xs.Length - 1; x++)
        for (var y = 0; y < ys.Length - 1; y++)
        {
            if (!occupied[x, y]) continue;
            var left = xs[x]; var right = xs[x + 1]; var bottom = ys[y]; var top = ys[y + 1];
            if (y == 0 || !occupied[x, y - 1]) AddEdge(new PointCm(left, bottom), new PointCm(right, bottom));
            if (x == xs.Length - 2 || !occupied[x + 1, y]) AddEdge(new PointCm(right, bottom), new PointCm(right, top));
            if (y == ys.Length - 2 || !occupied[x, y + 1]) AddEdge(new PointCm(right, top), new PointCm(left, top));
            if (x == 0 || !occupied[x - 1, y]) AddEdge(new PointCm(left, top), new PointCm(left, bottom));
        }
        if (edgeCount < 4) return null;

        var firstPoint = outgoing.Keys.OrderBy(point => point).First();
        var ring = new List<PointCm> { firstPoint };
        var used = new HashSet<(PointCm From, PointCm To)>();
        var current = firstPoint;
        while (used.Count < edgeCount)
        {
            if (!outgoing.TryGetValue(current, out var targets) || targets.Count != 1) return null;
            var next = targets[0];
            if (!used.Add((current, next))) return null;
            if (next == firstPoint) break;
            ring.Add(next);
            current = next;
        }
        if (used.Count != edgeCount) return null;
        try
        {
            var polygon = PolygonGeometry.Normalize(ring);
            return polygon.Vertices.Count <= DocumentLimits.MaxVerticesPerRing ? polygon : null;
        }
        catch (ArgumentException) { return null; }
        catch (OverflowException) { return null; }
    }

    private static long PolylineLength(IReadOnlyList<PointCm> points)
    {
        long length = 0;
        for (var index = 0; index + 1 < points.Count; index++)
            length = checked(length + Math.Abs((long)points[index + 1].X - points[index].X)
                + Math.Abs((long)points[index + 1].Y - points[index].Y));
        return length;
    }

    private static string RouteKey(PolygonCm polygon, Portal portalA, Portal portalB) =>
        string.Join(";", polygon.Vertices.Select(point => point.X + "," + point.Y)) + "/"
        + portalA.A.X + "," + portalA.A.Y + "/" + portalA.B.X + "," + portalA.B.Y + "/"
        + portalB.A.X + "," + portalB.A.Y + "/" + portalB.B.X + "," + portalB.B.Y;

    private sealed class VisibilityGraph
    {
        private readonly Box[] _obstacles;
        private readonly HashSet<PointCm> _candidatePoints;
        private readonly PointCm[] _nodes;
        private readonly List<(int Node, long Cost)>[] _edges;
        private readonly Dictionary<PointCm, int> _index;

        public VisibilityGraph(IReadOnlyList<Box> obstacles, IEnumerable<PointCm> endpoints)
        {
            _obstacles = obstacles.ToArray();
            var endpointPoints = endpoints.Where(PolygonGeometry.WithinBounds)
                .Where(point => !_obstacles.Any(box => box.ContainsStrict(point))).Distinct().ToArray();
            _candidatePoints = new HashSet<PointCm>(endpointPoints);
            var corners = new List<PointCm>();
            foreach (var obstacle in _obstacles)
            {
                corners.Add(new PointCm(obstacle.MinX, obstacle.MinY));
                corners.Add(new PointCm(obstacle.MinX, obstacle.MaxY));
                corners.Add(new PointCm(obstacle.MaxX, obstacle.MinY));
                corners.Add(new PointCm(obstacle.MaxX, obstacle.MaxY));
            }
            foreach (var corner in corners) AddNode(corner);
            foreach (var endpoint in endpointPoints)
                foreach (var obstacle in _obstacles) AddEndpointProjections(endpoint, obstacle);
            foreach (var corner in corners)
            {
                foreach (var obstacle in _obstacles)
                {
                    if (_candidatePoints.Count >= MaximumGraphNodes) break;
                    AddCornerProjections(corner, obstacle);
                }
                if (_candidatePoints.Count >= MaximumGraphNodes) break;
            }
            _nodes = _candidatePoints
                .OrderBy(point => point.Y).ThenBy(point => point.X).ToArray();
            _index = _nodes.Select((point, index) => (point, index)).ToDictionary(item => item.point, item => item.index);
            _edges = Enumerable.Range(0, _nodes.Length).Select(_ => new List<(int, long)>()).ToArray();
            ConnectAlignedRows(_nodes.Select((point, index) => (point, index)).GroupBy(item => item.point.Y)
                .Select(group => group.OrderBy(item => item.point.X).ToArray()));
            ConnectAlignedRows(_nodes.Select((point, index) => (point, index)).GroupBy(item => item.point.X)
                .Select(group => group.OrderBy(item => item.point.Y).ToArray()));
        }

        public Dictionary<PointCm, IReadOnlyList<PointCm>> FindShortestPaths(PointCm source, IEnumerable<PointCm> targets)
        {
            var result = new Dictionary<PointCm, IReadOnlyList<PointCm>>();
            if (!_index.TryGetValue(source, out var start)) return result;
            var distances = Enumerable.Repeat(long.MaxValue, _nodes.Length).ToArray();
            var previous = Enumerable.Repeat(-1, _nodes.Length).ToArray();
            var heap = new MinHeap();
            distances[start] = 0;
            heap.Push(start, 0);
            while (heap.TryPop(out var current, out var queuedCost))
            {
                if (queuedCost != distances[current]) continue;
                foreach (var (next, cost) in _edges[current])
                {
                    var candidate = checked(distances[current] + cost);
                    if (candidate >= distances[next]) continue;
                    distances[next] = candidate;
                    previous[next] = current;
                    heap.Push(next, candidate);
                }
            }

            foreach (var target in targets.Distinct())
            {
                if (!_index.TryGetValue(target, out var cursor)) continue;
                if (distances[cursor] == long.MaxValue) continue;
                var reversed = new List<PointCm>();
                while (cursor >= 0)
                {
                    reversed.Add(_nodes[cursor]);
                    if (cursor == start) break;
                    cursor = previous[cursor];
                }
                if (reversed[^1] != source) continue;
                reversed.Reverse();
                result[target] = reversed;
            }
            return result;
        }

        private void AddEndpointProjections(PointCm point, Box obstacle)
        {
            // Project onto every obstacle boundary, not only those whose box spans the
            // endpoint coordinate. These Hanan-grid intersections let an orthogonal route
            // change rows/columns around an obstacle and still reconnect to the destination.
            AddNode(new PointCm(obstacle.MinX, point.Y));
            AddNode(new PointCm(obstacle.MaxX, point.Y));
            AddNode(new PointCm(point.X, obstacle.MinY));
            AddNode(new PointCm(point.X, obstacle.MaxY));
        }

        private void AddCornerProjections(PointCm point, Box obstacle)
        {
            if (point.Y >= obstacle.MinY && point.Y <= obstacle.MaxY)
            {
                AddNode(new PointCm(obstacle.MinX, point.Y));
                AddNode(new PointCm(obstacle.MaxX, point.Y));
            }
            if (point.X >= obstacle.MinX && point.X <= obstacle.MaxX)
            {
                AddNode(new PointCm(point.X, obstacle.MinY));
                AddNode(new PointCm(point.X, obstacle.MaxY));
            }
        }

        private void AddNode(PointCm point)
        {
            if (pointsContainStrictlyBlocked(point)) return;
            if (!PolygonGeometry.WithinBounds(point)) return;
            if (_candidatePoints.Count < MaximumGraphNodes) _candidatePoints.Add(point);
        }

        private bool pointsContainStrictlyBlocked(PointCm point) => _obstacles.Any(box => box.ContainsStrict(point));

        private void ConnectAlignedRows(IEnumerable<(PointCm point, int index)[]> groups)
        {
            foreach (var group in groups)
            for (var index = 0; index + 1 < group.Length; index++)
            {
                var first = group[index];
                var second = group[index + 1];
                if (!SegmentIsClear(first.point, second.point)) continue;
                var cost = Math.Abs((long)second.point.X - first.point.X) + Math.Abs((long)second.point.Y - first.point.Y);
                _edges[first.index].Add((second.index, cost));
                _edges[second.index].Add((first.index, cost));
            }
        }

        private bool SegmentIsClear(PointCm a, PointCm b)
        {
            if (a.X == b.X)
            {
                var low = Math.Min(a.Y, b.Y); var high = Math.Max(a.Y, b.Y);
                return !_obstacles.Any(box => a.X > box.MinX && a.X < box.MaxX
                    && low < box.MaxY && high > box.MinY);
            }
            if (a.Y == b.Y)
            {
                var low = Math.Min(a.X, b.X); var high = Math.Max(a.X, b.X);
                return !_obstacles.Any(box => a.Y > box.MinY && a.Y < box.MaxY
                    && low < box.MaxX && high > box.MinX);
            }
            return false;
        }

        private sealed class MinHeap
        {
            private readonly List<(int Node, long Cost)> _items = new();

            public void Push(int node, long cost)
            {
                var index = _items.Count;
                _items.Add((node, cost));
                while (index > 0)
                {
                    var parent = (index - 1) / 2;
                    if (Compare(_items[parent], _items[index]) <= 0) break;
                    (_items[parent], _items[index]) = (_items[index], _items[parent]);
                    index = parent;
                }
            }

            public bool TryPop(out int node, out long cost)
            {
                if (_items.Count == 0) { node = -1; cost = 0; return false; }
                var first = _items[0];
                var lastIndex = _items.Count - 1;
                var last = _items[lastIndex];
                _items.RemoveAt(lastIndex);
                if (_items.Count > 0)
                {
                    _items[0] = last;
                    var index = 0;
                    while (true)
                    {
                        var left = index * 2 + 1;
                        if (left >= _items.Count) break;
                        var right = left + 1;
                        var child = right < _items.Count && Compare(_items[right], _items[left]) < 0 ? right : left;
                        if (Compare(_items[index], _items[child]) <= 0) break;
                        (_items[index], _items[child]) = (_items[child], _items[index]);
                        index = child;
                    }
                }
                node = first.Node;
                cost = first.Cost;
                return true;
            }

            private static int Compare((int Node, long Cost) left, (int Node, long Cost) right)
            {
                var cost = left.Cost.CompareTo(right.Cost);
                return cost != 0 ? cost : left.Node.CompareTo(right.Node);
            }
        }
    }
}
