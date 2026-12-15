namespace Dungeon.Core;

public sealed class PolygonPaint
{
    public string OwnerId { get; }
    public string? ConnectionId { get; }
    public IReadOnlyList<PointCm> Points { get; }
    public string Color { get; }
    public bool IsCorridor { get; }
    public PolygonPaint(string ownerId, IEnumerable<PointCm> points, string color, bool isCorridor, string? connectionId = null)
    { OwnerId = ownerId; ConnectionId = connectionId; Points = Array.AsReadOnly(points.ToArray()); Color = color; IsCorridor = isCorridor; }
}

public sealed class WallStroke
{
    public string OwnerId { get; }
    public PointCm A { get; }
    public PointCm B { get; }
    public string Color { get; }
    public WallStroke(string ownerId, PointCm a, PointCm b, string color) { OwnerId = ownerId; A = a; B = b; Color = color; }
}

public sealed class DoorGlyph
{
    public string Id { get; }
    public string RoomId { get; }
    public string ConnectionId { get; }
    public PointCm A { get; }
    public PointCm B { get; }
    public string Color { get; }
    public bool CanMoveHandle { get; }
    public DoorGlyph(string id, string roomId, string connectionId, PointCm a, PointCm b, string color, bool canMoveHandle)
    { Id = id; RoomId = roomId; ConnectionId = connectionId; A = a; B = b; Color = color; CanMoveHandle = canMoveHandle; }
}

public sealed class CorridorPathHandle
{
    public string ConnectionId { get; }
    public int SegmentIndex { get; }
    public PointCm Position { get; }
    public bool IsVertical { get; }
    public CorridorPathHandle(string connectionId, int segmentIndex, PointCm position, bool isVertical)
    { ConnectionId = connectionId; SegmentIndex = segmentIndex; Position = position; IsVertical = isVertical; }
}

public sealed class SplineControlHandle
{
    public string ConnectionId { get; }
    public int SpanIndex { get; }
    public int ControlPointIndex { get; }
    public PointHalfCm Position { get; }
    public PointHalfCm TangentAnchor { get; }
    public SplineControlHandle(string connectionId, int spanIndex, int controlPointIndex,
        PointHalfCm position, PointHalfCm tangentAnchor)
    {
        ConnectionId = connectionId;
        SpanIndex = spanIndex;
        ControlPointIndex = controlPointIndex;
        Position = position;
        TangentAnchor = tangentAnchor;
    }
}

public sealed class SplineAnchorPoint
{
    public string ConnectionId { get; }
    public int AnchorIndex { get; }
    public PointHalfCm Position { get; }
    public SplineAnchorPoint(string connectionId, int anchorIndex, PointHalfCm position)
    { ConnectionId = connectionId; AnchorIndex = anchorIndex; Position = position; }
}

/// <summary>Presentation path derived from authored spline controls; never a navigation or collision surface.</summary>
public sealed class SplineCenterlinePath
{
    public string ConnectionId { get; }
    public IReadOnlyList<PointHalfCm> Points { get; }
    /// <summary>True when the current controls can produce a physical polygon, independently of document validity.</summary>
    public bool HasReliableFootprint { get; }
    public bool IsApproximate { get; }
    /// <summary>Editor display width in centimeters; not a physical footprint guarantee.</summary>
    public int VisualWidthCm { get; }
    public string VisualColor { get; }

    public SplineCenterlinePath(string connectionId, IEnumerable<PointHalfCm> points,
        bool hasReliableFootprint, bool isApproximate, int visualWidthCm, string fillColor)
    {
        ConnectionId = connectionId;
        Points = Array.AsReadOnly(points.ToArray());
        HasReliableFootprint = hasReliableFootprint;
        IsApproximate = isApproximate;
        VisualWidthCm = visualWidthCm;
        VisualColor = fillColor;
    }
}

public sealed class RoomLabel
{
    public string RoomId { get; }
    public string Text { get; }
    public PointCm Center { get; }
    public int MaximumWidthCm { get; }
    public string Color { get; }
    public RoomLabel(string roomId, string text, PointCm center, string color, int maximumWidthCm = 0)
    { RoomId = roomId; Text = text; Center = center; Color = color; MaximumWidthCm = maximumWidthCm; }
}

public sealed class MapScene
{
    public string Background { get; }
    public string GridColor { get; }
    public IReadOnlyList<PolygonPaint> Fills { get; }
    public IReadOnlyList<WallStroke> Walls { get; }
    public IReadOnlyList<DoorGlyph> Doors { get; }
    public IReadOnlyList<CorridorPathHandle> CorridorPathHandles { get; }
    public IReadOnlyList<SplineControlHandle> SplineControlHandles { get; }
    public IReadOnlyList<SplineAnchorPoint> SplineAnchorPoints { get; }
    public IReadOnlyList<SplineCenterlinePath> SplineCenterlines { get; }
    public IReadOnlyList<RoomLabel> Labels { get; }
    public int GridSpacingCm { get; }
    public int MinX { get; }
    public int MinY { get; }
    public int MaxX { get; }
    public int MaxY { get; }
    public MapScene(string background, string gridColor, IEnumerable<PolygonPaint> fills, IEnumerable<WallStroke> walls,
        IEnumerable<DoorGlyph> doors, IEnumerable<RoomLabel> labels, int minX, int minY, int maxX, int maxY,
        int gridSpacingCm = 150, IEnumerable<CorridorPathHandle>? corridorPathHandles = null,
        IEnumerable<SplineControlHandle>? splineControlHandles = null,
        IEnumerable<SplineAnchorPoint>? splineAnchorPoints = null,
        IEnumerable<SplineCenterlinePath>? splineCenterlines = null)
    {
        Background = background; GridColor = gridColor; Fills = Array.AsReadOnly(fills.ToArray());
        Walls = Array.AsReadOnly(walls.ToArray()); Doors = Array.AsReadOnly(doors.ToArray()); Labels = Array.AsReadOnly(labels.ToArray());
        CorridorPathHandles = Array.AsReadOnly((corridorPathHandles ?? Array.Empty<CorridorPathHandle>()).ToArray());
        SplineControlHandles = Array.AsReadOnly((splineControlHandles ?? Array.Empty<SplineControlHandle>()).ToArray());
        SplineAnchorPoints = Array.AsReadOnly((splineAnchorPoints ?? Array.Empty<SplineAnchorPoint>()).ToArray());
        SplineCenterlines = Array.AsReadOnly((splineCenterlines ?? Array.Empty<SplineCenterlinePath>()).ToArray());
        MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; GridSpacingCm = gridSpacingCm;
    }
}

public static class DungeonSceneBuilder
{
    public static MapScene Build(DungeonDocument document)
    {
        var fills = new List<PolygonPaint>();
        var walls = new List<WallStroke>();
        var doors = new List<DoorGlyph>();
        var pathHandles = new List<CorridorPathHandle>();
        var splineControlHandles = new List<SplineControlHandle>();
        var splineAnchorPoints = new List<SplineAnchorPoint>();
        var splineCenterlines = new List<SplineCenterlinePath>();
        var currentCorridorPolygons = new Dictionary<string, PolygonCm?>(StringComparer.Ordinal);
        var labels = new List<RoomLabel>();
        var allDoors = document.Doors.ToArray();

        foreach (var corridor in document.Corridors.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            PolygonCm? visiblePolygon = corridor.Polygon;
            if (corridor.Route.Mode == CorridorRouteMode.Spline)
            {
                visiblePolygon = null;
                var connection = document.Connections.FirstOrDefault(item => item.Id == corridor.ConnectionId);
                var centerline = SplineRouteGeometry.BuildPreviewCenterline(corridor.Route.SplineSegments,
                    out var approximate);
                var footprintAvailable = false;
                if (connection != null && SplineRouteGeometry.TryMaterialize(document, connection,
                        corridor.Route.SplineSegments, out var currentPolygon, out _))
                {
                    visiblePolygon = currentPolygon;
                    footprintAvailable = true;
                }
                splineCenterlines.Add(new SplineCenterlinePath(corridor.ConnectionId, centerline,
                    footprintAvailable, approximate, DocumentLimits.MinimumPassageWidthCm,
                    document.Appearance.CorridorFill));
            }

            currentCorridorPolygons[corridor.Id] = visiblePolygon;
            if (visiblePolygon == null) continue;
            fills.Add(new PolygonPaint(corridor.Id, visiblePolygon.Vertices, document.Appearance.CorridorFill, true, corridor.ConnectionId));
            AddWallStrokes(walls, corridor.Id, visiblePolygon, allDoors.Where(door => door.CorridorId == corridor.Id), document.Appearance.WallColor);
        }
        foreach (var room in document.Rooms.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            fills.Add(new PolygonPaint(room.Id, room.Polygon.Vertices, document.Appearance.RoomFill, false));
            AddWallStrokes(walls, room.Id, room.Polygon, allDoors.Where(door => door.RoomId == room.Id), document.Appearance.WallColor);
            var (labelCenter, labelWidth) = InteriorLabelPosition(room.Polygon);
            labels.Add(new RoomLabel(room.Id, room.DisplayLabel, labelCenter, document.Appearance.LabelColor, labelWidth));
        }
        var corridorById = document.Corridors.ToDictionary(item => item.Id, StringComparer.Ordinal);
        foreach (var door in allDoors.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var corridor = corridorById[door.CorridorId];
            var currentPolygon = currentCorridorPolygons.GetValueOrDefault(corridor.Id);
            var canMoveHandle = (door.A.X == door.B.X || door.A.Y == door.B.Y)
                && currentPolygon != null && currentPolygon.Vertices.Contains(door.A) && currentPolygon.Vertices.Contains(door.B);
            doors.Add(new DoorGlyph(door.Id, door.RoomId, corridor.ConnectionId, door.A, door.B,
                document.Appearance.DoorColor, canMoveHandle));
        }

        foreach (var corridor in document.Corridors.Where(item =>
                     (item.Route.Mode is CorridorRouteMode.Automatic or CorridorRouteMode.Manual) && item.Route.Bends.Count > 0))
        {
            var connection = document.Connections.FirstOrDefault(item => item.Id == corridor.ConnectionId);
            var fromDoor = connection == null ? null : allDoors.FirstOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId);
            var toDoor = connection == null ? null : allDoors.FirstOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId);
            if (fromDoor == null || toDoor == null) continue;
            var path = new[] { Midpoint(fromDoor.A, fromDoor.B) }.Concat(corridor.Route.Bends).Append(Midpoint(toDoor.A, toDoor.B)).ToArray();
            for (var segment = 1; segment < path.Length - 2; segment++)
                pathHandles.Add(new CorridorPathHandle(corridor.ConnectionId, segment,
                    Midpoint(path[segment], path[segment + 1]), path[segment].X == path[segment + 1].X));
        }

        foreach (var corridor in document.Corridors.Where(item => item.Route.Mode == CorridorRouteMode.Spline))
        {
            var spans = corridor.Route.SplineSegments;
            if (spans.Count == 0) continue;
            splineAnchorPoints.Add(new SplineAnchorPoint(corridor.ConnectionId, 0, spans[0].Start));
            for (var index = 0; index < spans.Count; index++)
            {
                var span = spans[index];
                splineControlHandles.Add(new SplineControlHandle(corridor.ConnectionId, index, 1,
                    span.Control1, span.Start));
                splineControlHandles.Add(new SplineControlHandle(corridor.ConnectionId, index, 2,
                    span.Control2, span.End));
                splineAnchorPoints.Add(new SplineAnchorPoint(corridor.ConnectionId, index + 1, span.End));
            }
        }

        var boundaryPoints = document.Rooms.SelectMany(room => room.Polygon.Vertices)
            .Concat(currentCorridorPolygons.Values.Where(polygon => polygon != null)
                .SelectMany(polygon => polygon!.Vertices)).ToList();
        var halfUnitPoints = splineCenterlines.SelectMany(path => path.Points)
            .Concat(splineControlHandles.Select(handle => handle.Position))
            .Concat(splineAnchorPoints.Select(anchor => anchor.Position)).ToArray();
        if (boundaryPoints.Count == 0 && halfUnitPoints.Length == 0)
            return new MapScene(document.Appearance.Background, document.Appearance.GridColor, fills, walls, doors, labels,
                0, 0, 0, 0, corridorPathHandles: pathHandles,
                splineControlHandles: splineControlHandles, splineAnchorPoints: splineAnchorPoints,
                splineCenterlines: splineCenterlines);
        var boundsPoints = boundaryPoints.ToList();
        foreach (var point in halfUnitPoints)
        {
            boundsPoints.Add(new PointCm((int)Math.Floor(point.X2 / 2d), (int)Math.Floor(point.Y2 / 2d)));
            boundsPoints.Add(new PointCm((int)Math.Ceiling(point.X2 / 2d), (int)Math.Ceiling(point.Y2 / 2d)));
        }
        var minXAll = boundsPoints.Min(point => point.X);
        var maxXAll = boundsPoints.Max(point => point.X);
        var minYAll = boundsPoints.Min(point => point.Y);
        var maxYAll = boundsPoints.Max(point => point.Y);
        return new MapScene(document.Appearance.Background, document.Appearance.GridColor, fills, walls, doors, labels,
            minXAll, minYAll, maxXAll, maxYAll, corridorPathHandles: pathHandles,
            splineControlHandles: splineControlHandles, splineAnchorPoints: splineAnchorPoints,
            splineCenterlines: splineCenterlines);
    }

    private static void AddWallStrokes(List<WallStroke> output, string ownerId, PolygonCm polygon,
        IEnumerable<DoorModel> openings, string color)
    {
        var doors = openings.ToArray();
        for (var i = 0; i < polygon.Vertices.Count; i++)
        {
            var start = polygon.Vertices[i]; var end = polygon.Vertices[(i + 1) % polygon.Vertices.Count];
            var edgeX = (long)end.X - start.X;
            var edgeY = (long)end.Y - start.Y;
            var edgeLengthSquared = edgeX * edgeX + edgeY * edgeY;
            var intervals = doors
                .Where(door => PolygonGeometry.OnSegment(start, end, door.A) && PolygonGeometry.OnSegment(start, end, door.B))
                .Select(door =>
                {
                    var a = Projection(door.A, start, edgeX, edgeY);
                    var b = Projection(door.B, start, edgeX, edgeY);
                    return a <= b ? (Low: a, High: b, LowPoint: door.A, HighPoint: door.B)
                        : (Low: b, High: a, LowPoint: door.B, HighPoint: door.A);
                })
                .OrderBy(interval => interval.Low).ToArray();
            var cursor = 0L;
            var cursorPoint = start;
            foreach (var interval in intervals)
            {
                if (interval.Low > cursor)
                    output.Add(new WallStroke(ownerId, cursorPoint, interval.LowPoint, color));
                if (interval.High > cursor)
                {
                    cursor = interval.High;
                    cursorPoint = interval.HighPoint;
                }
            }
            if (cursor < edgeLengthSquared) output.Add(new WallStroke(ownerId, cursorPoint, end, color));
        }
    }

    private static long Projection(PointCm point, PointCm origin, long edgeX, long edgeY) =>
        checked(((long)point.X - origin.X) * edgeX + ((long)point.Y - origin.Y) * edgeY);

    private static PointCm Midpoint(PointCm a, PointCm b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static (PointCm Center, int Width) InteriorLabelPosition(PolygonCm polygon)
    {
        var ys = polygon.Vertices.Select(point => point.Y).Distinct().OrderBy(value => value).ToArray();
        PointCm best = default;
        var bestWidth = 0;
        long bestArea = -1;
        for (var band = 0; band + 1 < ys.Length; band++)
        {
            var low = ys[band]; var high = ys[band + 1];
            if ((long)high - low < 2) continue;
            var y = low + (high - low) / 2;
            var scanY = ((double)low + high) / 2;
            var crossings = new List<double>();
            for (var index = 0; index < polygon.Vertices.Count; index++)
            {
                var a = polygon.Vertices[index]; var b = polygon.Vertices[(index + 1) % polygon.Vertices.Count];
                if ((a.Y > scanY) == (b.Y > scanY)) continue;
                crossings.Add(a.X + (scanY - a.Y) * ((double)b.X - a.X) / ((double)b.Y - a.Y));
            }
            crossings.Sort();
            for (var index = 0; index + 1 < crossings.Count; index += 2)
            {
                var width = (int)Math.Floor(crossings[index + 1] - crossings[index]);
                if (width < bestWidth) continue;
                var center = new PointCm((int)Math.Round((crossings[index] + crossings[index + 1]) / 2,
                    MidpointRounding.AwayFromZero), y);
                if (PolygonGeometry.PointLocation(polygon, center) != 1) continue;
                var area = checked((long)width * (high - low));
                if (width == bestWidth && area <= bestArea) continue;
                best = center; bestWidth = width; bestArea = area;
            }
        }
        if (bestWidth > 0) return (best, bestWidth);

        var minX = polygon.Vertices.Min(point => point.X); var maxX = polygon.Vertices.Max(point => point.X);
        var minY = polygon.Vertices.Min(point => point.Y); var maxY = polygon.Vertices.Max(point => point.Y);
        var fallback = new PointCm((int)(((long)minX + maxX) / 2), (int)(((long)minY + maxY) / 2));
        if (PolygonGeometry.PointLocation(polygon, fallback) != 1)
        {
            var vertices = polygon.Vertices;
            var areaTwice = PolygonGeometry.SignedAreaTwice(vertices);
            double centroidX = 0; double centroidY = 0;
            for (var index = 0; index < vertices.Count; index++)
            {
                var a = vertices[index]; var b = vertices[(index + 1) % vertices.Count];
                var cross = (double)a.X * b.Y - (double)b.X * a.Y;
                centroidX += (a.X + b.X) * cross;
                centroidY += (a.Y + b.Y) * cross;
            }
            fallback = areaTwice == 0 ? fallback : new PointCm(
                (int)Math.Round(centroidX / (3 * areaTwice), MidpointRounding.AwayFromZero),
                (int)Math.Round(centroidY / (3 * areaTwice), MidpointRounding.AwayFromZero));
        }
        return (fallback, Math.Max(1, maxX - minX));
    }
}

public static class SceneHitTest
{
    public static string? RoomAt(MapScene scene, double xCm, double yCm)
    {
        for (var i = scene.Fills.Count - 1; i >= 0; i--)
        {
            var fill = scene.Fills[i];
            if (fill.IsCorridor) continue;
            if (PolygonGeometry.ContainsPoint(new PolygonCm(fill.Points), xCm, yCm)) return fill.OwnerId;
        }
        return null;
    }

    /// <summary>Returns corridor connection identities under or within the supplied map-space tolerance.</summary>
    public static IReadOnlyList<string> PassageCandidatesAt(MapScene scene, double xCm, double yCm, double toleranceCm = 0)
    {
        var toleranceSquared = Math.Max(0, toleranceCm) * Math.Max(0, toleranceCm);
        var polygonCandidates = scene.Fills
            .Where(fill => fill.IsCorridor && !string.IsNullOrWhiteSpace(fill.ConnectionId))
            .Select(fill => (ConnectionId: fill.ConnectionId!, DistanceSquared: DistanceSquaredToPolygon(fill.Points, xCm, yCm)))
            .Where(candidate => candidate.DistanceSquared <= toleranceSquared);
        var unmaterializedSplineCandidates = scene.SplineCenterlines
            .Where(path => !path.HasReliableFootprint && !string.IsNullOrWhiteSpace(path.ConnectionId))
            .Select(path => (ConnectionId: path.ConnectionId,
                DistanceSquared: DistanceSquaredToPolyline(path.Points, xCm, yCm), WidthCm: path.VisualWidthCm))
            .Where(candidate => candidate.DistanceSquared <= Math.Pow(
                candidate.WidthCm / 2d + Math.Max(0, toleranceCm), 2))
            .Select(candidate => (candidate.ConnectionId, candidate.DistanceSquared));
        return polygonCandidates.Concat(unmaterializedSplineCandidates)
            .GroupBy(candidate => candidate.ConnectionId, StringComparer.Ordinal)
            .Select(group => (ConnectionId: group.Key, DistanceSquared: group.Min(candidate => candidate.DistanceSquared)))
            .OrderBy(candidate => candidate.DistanceSquared)
            .ThenBy(candidate => candidate.ConnectionId, StringComparer.Ordinal)
            .Select(candidate => candidate.ConnectionId)
            .ToArray();
    }

    private static double DistanceSquaredToPolyline(IReadOnlyList<PointHalfCm> points, double x, double y)
    {
        if (points.Count < 2) return double.PositiveInfinity;
        var minimum = double.PositiveInfinity;
        for (var index = 0; index + 1 < points.Count; index++)
        {
            var aX = points[index].X2 / 2d;
            var aY = points[index].Y2 / 2d;
            var edgeX = points[index + 1].X2 / 2d - aX;
            var edgeY = points[index + 1].Y2 / 2d - aY;
            var lengthSquared = edgeX * edgeX + edgeY * edgeY;
            var projection = lengthSquared <= 0 ? 0
                : Math.Clamp(((x - aX) * edgeX + (y - aY) * edgeY) / lengthSquared, 0, 1);
            var deltaX = x - (aX + projection * edgeX);
            var deltaY = y - (aY + projection * edgeY);
            minimum = Math.Min(minimum, deltaX * deltaX + deltaY * deltaY);
        }
        return minimum;
    }

    private static double DistanceSquaredToPolygon(IReadOnlyList<PointCm> points, double x, double y)
    {
        if (points.Count < 3) return double.PositiveInfinity;
        var polygon = new PolygonCm(points);
        if (PolygonGeometry.ContainsPoint(polygon, x, y)) return 0;

        var minimum = double.PositiveInfinity;
        for (var index = 0; index < points.Count; index++)
        {
            var a = points[index];
            var b = points[(index + 1) % points.Count];
            var edgeX = (double)b.X - a.X;
            var edgeY = (double)b.Y - a.Y;
            var lengthSquared = edgeX * edgeX + edgeY * edgeY;
            var projection = lengthSquared <= 0 ? 0
                : Math.Clamp(((x - a.X) * edgeX + (y - a.Y) * edgeY) / lengthSquared, 0, 1);
            var deltaX = x - (a.X + projection * edgeX);
            var deltaY = y - (a.Y + projection * edgeY);
            minimum = Math.Min(minimum, deltaX * deltaX + deltaY * deltaY);
        }
        return minimum;
    }
}
