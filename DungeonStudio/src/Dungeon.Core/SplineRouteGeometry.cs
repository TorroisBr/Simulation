using System.Numerics;

namespace Dungeon.Core;

/// <summary>Deterministically converts authored cubic splines into validated integer corridor footprints.</summary>
public static class SplineRouteGeometry
{
    private static readonly (int Numerator, int Denominator)[] AnchorSplitFractions =
    {
        (1, 2), (3, 8), (5, 8), (1, 4), (3, 4), (1, 8), (7, 8)
    };

    public const int MaximumSpans = DocumentLimits.MaxSplineSpans;
    public const int MaximumCenterlinePoints = DocumentLimits.MaxSplineCenterlinePoints;
    public const int MaximumSubdivisionDepth = 12;
    public const int FlatnessToleranceCm = 5;

    private const int MaximumPreviewCenterlinePoints = 2_048;
    private const long FixedScale = 1_024;
    private const long FlatnessToleranceFixed = FlatnessToleranceCm * 2L * FixedScale;
    private const int OffsetSafetyMarginCm = FlatnessToleranceCm + 1;
    private const long HalfWidthUnits =
        (DocumentLimits.MinimumPassageWidthCm / 2L + OffsetSafetyMarginCm) * 2L;
    private const long MaximumMiterUnits = HalfWidthUnits * 4;
    private const long MinimumCurvatureRadiusUnits =
        (DocumentLimits.MinimumPassageWidthCm / 2L + OffsetSafetyMarginCm + 10L) * 2L;

    private readonly struct FixedPoint
    {
        public long X { get; }
        public long Y { get; }
        public FixedPoint(long x, long y) { X = x; Y = y; }
    }

    /// <summary>Creates a deterministic one-span route from the exact portal centers and wall normals.</summary>
    public static bool TryCreateInitialRoute(DungeonDocument document, ConnectionModel connection,
        out IReadOnlyList<CubicBezierSegment> segments, out string error)
    {
        segments = Array.Empty<CubicBezierSegment>();
        error = string.Empty;
        var corridors = document.Corridors.Where(item => item.ConnectionId == connection.Id).Take(2).ToArray();
        if (corridors.Length != 1)
        {
            error = "Passage must have exactly one physical corridor before spline conversion.";
            return false;
        }
        var corridorId = corridors[0].Id;
        var fromDoor = document.Doors.SingleOrDefault(door => door.CorridorId == corridorId && door.RoomId == connection.FromRoomId);
        var toDoor = document.Doors.SingleOrDefault(door => door.CorridorId == corridorId && door.RoomId == connection.ToRoomId);
        var fromRoom = document.Rooms.SingleOrDefault(room => room.Id == connection.FromRoomId);
        var toRoom = document.Rooms.SingleOrDefault(room => room.Id == connection.ToRoomId);
        if (fromDoor == null || toDoor == null || fromRoom == null || toRoom == null
            || !TryGetOutwardNormal(fromRoom, fromDoor, out var fromNormalX, out var fromNormalY)
            || !TryGetOutwardNormal(toRoom, toDoor, out var toNormalX, out var toNormalY))
        {
            error = "Passage portals must lie on supported endpoint room walls before spline conversion.";
            return false;
        }

        try
        {
            var start = DoorCenter(fromDoor);
            var end = DoorCenter(toDoor);
            var dx = (long)end.X2 - start.X2;
            var dy = (long)end.Y2 - start.Y2;
            var chordSquared = checked(dx * dx + dy * dy);
            var chordLength = IntegerSquareRoot(chordSquared);
            if (chordLength == 0)
            {
                error = "Portal centers must be distinct before spline conversion.";
                return false;
            }
            var desiredTangentSquared = (BigInteger)chordLength * chordLength / 9;
            if (!TryPointAlongNormal(start, fromNormalX, fromNormalY, desiredTangentSquared, out var control1)
                || !TryPointAlongNormal(end, toNormalX, toNormalY, desiredTangentSquared, out var control2))
            {
                error = "Spline controls could not be placed within the supported route bounds.";
                return false;
            }
            var candidate = Array.AsReadOnly(new[] { new CubicBezierSegment(start, control1, control2, end) });
            if (!TryMaterialize(document, connection, candidate, out _, out error)) return false;
            segments = candidate;
            return true;
        }
        catch (OverflowException)
        {
            error = "Spline controls exceed the supported route bounds.";
            return false;
        }
    }

    /// <summary>
    /// Smooths a bounded orthogonal route into cubic spans around its corners. Used only as an
    /// explicit repair candidate; the physical footprint is materialized and validated by callers.
    /// </summary>
    public static bool TryCreateFromOrthogonalCenterLine(DungeonDocument document, ConnectionModel connection,
        IReadOnlyList<PointCm> centerLine, out IReadOnlyList<CubicBezierSegment> segments,
        out PolygonCm polygon, out string error)
    {
        segments = Array.Empty<CubicBezierSegment>();
        polygon = new PolygonCm(Array.Empty<PointCm>());
        error = string.Empty;
        if (centerLine == null || centerLine.Count < 2)
        {
            error = "The bounded route repair did not return a usable centerline.";
            return false;
        }

        var points = new List<PointCm>();
        foreach (var point in centerLine)
        {
            if (points.Count > 0 && points[^1] == point) continue;
            if (points.Count >= 2)
            {
                var first = points[^1];
                var previous = points[^2];
                var firstX = (long)first.X - previous.X;
                var firstY = (long)first.Y - previous.Y;
                var nextX = (long)point.X - first.X;
                var nextY = (long)point.Y - first.Y;
                if (firstX * nextY - firstY * nextX == 0 && firstX * nextX + firstY * nextY > 0)
                    points.RemoveAt(points.Count - 1);
            }
            points.Add(point);
        }
        var cornerCount = Math.Max(0, points.Count - 2);
        if (points.Count < 2 || Enumerable.Range(0, points.Count - 1)
                .Any(index => points[index].X != points[index + 1].X && points[index].Y != points[index + 1].Y))
        {
            error = "The bounded route repair must remain horizontal or vertical.";
            return false;
        }
        var requiredSpanCount = 1 + cornerCount * 2;
        if (requiredSpanCount > MaximumSpans)
        {
            error = $"The bounded route needs {requiredSpanCount} spline spans, above the supported {MaximumSpans}-span limit.";
            return false;
        }

        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        var fromDoor = corridor == null ? null : document.Doors.SingleOrDefault(door => door.CorridorId == corridor.Id
            && door.RoomId == connection.FromRoomId);
        var toDoor = corridor == null ? null : document.Doors.SingleOrDefault(door => door.CorridorId == corridor.Id
            && door.RoomId == connection.ToRoomId);
        if (fromDoor == null || toDoor == null)
        {
            error = "The bounded route repair lost one of its portal endpoints.";
            return false;
        }

        for (var scalePercent = 100; scalePercent >= 70; scalePercent -= 10)
        {
            try
            {
                var anchors = new List<PointHalfCm>
                {
                    DoorCenter(fromDoor)
                };
                var corners = new Dictionary<int, (long InX, long InY, long OutX, long OutY, long Handle)>();
                for (var index = 1; index < points.Count - 1; index++)
                {
                    var previous = points[index - 1];
                    var knot = points[index];
                    var following = points[index + 1];
                    var inX = Math.Sign((long)knot.X - previous.X);
                    var inY = Math.Sign((long)knot.Y - previous.Y);
                    var outX = Math.Sign((long)following.X - knot.X);
                    var outY = Math.Sign((long)following.Y - knot.Y);
                    if (inX * outX + inY * outY != 0)
                    {
                        error = "The bounded route repair contains a reversal or unsupported corner.";
                        return false;
                    }
                    var incomingLength = Math.Abs((long)knot.X - previous.X);
                    var incomingLengthY = Math.Abs((long)knot.Y - previous.Y);
                    incomingLength += incomingLengthY;
                    var outgoingLength = Math.Abs((long)following.X - knot.X)
                        + Math.Abs((long)following.Y - knot.Y);
                    var radius = Math.Min(400L, Math.Min(incomingLength, outgoingLength) / 3);
                    radius = radius * scalePercent / 100;
                    if (radius < 150)
                    {
                        error = "The route repair has too little room to create a physically safe rounded bend.";
                        return false;
                    }

                    var approach = new PointCm(checked((int)(knot.X - inX * radius)),
                        checked((int)(knot.Y - inY * radius)));
                    var depart = new PointCm(checked((int)(knot.X + outX * radius)),
                        checked((int)(knot.Y + outY * radius)));
                    anchors.Add(new PointHalfCm(checked(approach.X * 2), checked(approach.Y * 2)));
                    var cornerSpanIndex = anchors.Count - 1;
                    anchors.Add(new PointHalfCm(checked(depart.X * 2), checked(depart.Y * 2)));
                    var handle = Math.Max(1, (long)Math.Round(radius * 2 * 0.5522847498307936,
                        MidpointRounding.AwayFromZero));
                    corners.Add(cornerSpanIndex, (inX, inY, outX, outY, handle));
                }
                anchors.Add(DoorCenter(toDoor));

                var result = new CubicBezierSegment[anchors.Count - 1];
                for (var index = 0; index < result.Length; index++)
                {
                    var start = anchors[index];
                    var end = anchors[index + 1];
                    if (corners.TryGetValue(index, out var corner))
                    {
                        var control1 = new PointHalfCm(checked((int)(start.X2 + corner.InX * corner.Handle)),
                            checked((int)(start.Y2 + corner.InY * corner.Handle)));
                        var control2 = new PointHalfCm(checked((int)(end.X2 - corner.OutX * corner.Handle)),
                            checked((int)(end.Y2 - corner.OutY * corner.Handle)));
                        result[index] = new CubicBezierSegment(start, control1, control2, end);
                    }
                    else
                    {
                        var directionX = Math.Sign((long)end.X2 - start.X2);
                        var directionY = Math.Sign((long)end.Y2 - start.Y2);
                        var length = Math.Abs((long)end.X2 - start.X2) + Math.Abs((long)end.Y2 - start.Y2);
                        var handle = Math.Max(1, length / 3);
                        var control1 = new PointHalfCm(checked((int)(start.X2 + directionX * handle)),
                            checked((int)(start.Y2 + directionY * handle)));
                        var control2 = new PointHalfCm(checked((int)(end.X2 - directionX * handle)),
                            checked((int)(end.Y2 - directionY * handle)));
                        result[index] = new CubicBezierSegment(start, control1, control2, end);
                    }
                }

                var candidate = Array.AsReadOnly(result);
                if (!TryMaterialize(document, connection, candidate, out var candidatePolygon, out error)) continue;
                segments = candidate;
                polygon = candidatePolygon;
                return true;
            }
            catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
            {
                error = "The bounded route repair exceeds the supported spline coordinate range.";
            }
        }
        return false;
    }

    /// <summary>
    /// Builds an editor centerline from the authored controls. It uses the same adaptive flattening
    /// and tolerance as the physical footprint when representable; extreme drafts fall back to a
    /// bounded curve sample so the authored route remains visible.
    /// </summary>
    public static IReadOnlyList<PointHalfCm> BuildPreviewCenterline(
        IReadOnlyList<CubicBezierSegment> segments, out bool isApproximate)
    {
        isApproximate = false;
        if (segments == null || segments.Count == 0 || segments.Count > MaximumSpans)
        {
            isApproximate = true;
            return Array.Empty<PointHalfCm>();
        }

        try
        {
            var flattened = new List<PointHalfCm> { segments[0].Start };
            var complete = true;
            foreach (var segment in segments)
            {
                if (AppendFlattened(Fixed(segment.Start), Fixed(segment.Control1), Fixed(segment.Control2),
                        Fixed(segment.End), 0, flattened, MaximumPreviewCenterlinePoints, out _)) continue;
                complete = false;
                break;
            }

            RemoveConsecutiveDuplicates(flattened);
            if (complete && flattened.Count >= 2)
                return Array.AsReadOnly(flattened.ToArray());
        }
        catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
        {
        }

        isApproximate = true;
        var sampled = new List<PointHalfCm> { segments[0].Start };
        foreach (var segment in segments)
        {
            for (var sample = 1; sample <= 32; sample++)
            {
                var t = sample / 32d;
                var inverse = 1 - t;
                var a = inverse * inverse * inverse;
                var b = 3 * inverse * inverse * t;
                var c = 3 * inverse * t * t;
                var d = t * t * t;
                var point = new PointHalfCm(
                    checked((int)Math.Round(a * segment.Start.X2 + b * segment.Control1.X2
                        + c * segment.Control2.X2 + d * segment.End.X2, MidpointRounding.AwayFromZero)),
                    checked((int)Math.Round(a * segment.Start.Y2 + b * segment.Control1.Y2
                        + c * segment.Control2.Y2 + d * segment.End.Y2, MidpointRounding.AwayFromZero)));
                if (sampled[^1] != point) sampled.Add(point);
            }
        }
        return Array.AsReadOnly(sampled.ToArray());
    }

    public static bool TryMaterialize(DungeonDocument document, ConnectionModel connection,
        IReadOnlyList<CubicBezierSegment> segments, out PolygonCm polygon, out string error)
    {
        polygon = new PolygonCm(Array.Empty<PointCm>());
        error = string.Empty;
        try
        {
            if (segments == null || segments.Count == 0 || segments.Count > MaximumSpans)
            {
                error = $"A spline passage must contain between 1 and {MaximumSpans} cubic spans.";
                return false;
            }

            var corridors = document.Corridors.Where(item => item.ConnectionId == connection.Id).Take(2).ToArray();
            if (corridors.Length != 1)
            {
                error = "Connection must have exactly one physical corridor before its spline can be edited.";
                return false;
            }

            var corridor = corridors[0];
            var fromDoors = document.Doors.Where(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId).Take(2).ToArray();
            var toDoors = document.Doors.Where(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId).Take(2).ToArray();
            var fromRooms = document.Rooms.Where(room => room.Id == connection.FromRoomId).Take(2).ToArray();
            var toRooms = document.Rooms.Where(room => room.Id == connection.ToRoomId).Take(2).ToArray();
            if (fromDoors.Length != 1 || toDoors.Length != 1 || fromRooms.Length != 1 || toRooms.Length != 1)
            {
                error = "Connection must have exactly one room and one portal at each spline endpoint.";
                return false;
            }

            var fromDoor = fromDoors[0];
            var toDoor = toDoors[0];
            var start = DoorCenter(fromDoor);
            var end = DoorCenter(toDoor);
            if (segments[0].Start != start || segments[segments.Count - 1].End != end)
            {
                error = "Spline endpoints must remain fixed at the exact centers of their room portals.";
                return false;
            }

            if (!TryGetOutwardNormal(fromRooms[0], fromDoor, out var fromNormalX, out var fromNormalY)
                || !TryGetOutwardNormal(toRooms[0], toDoor, out var toNormalX, out var toNormalY))
            {
                error = "Spline portals must lie on a single supported room wall segment.";
                return false;
            }

            if (!HasMinimumPortalWidth(fromDoor) || !HasMinimumPortalWidth(toDoor))
            {
                error = $"Spline portals must be at least {DocumentLimits.MinimumPassageWidthCm} cm wide.";
                return false;
            }

            for (var index = 0; index < segments.Count; index++)
            {
                var segment = segments[index];
                if (!WithinSplineBounds(segment.Start) || !WithinSplineBounds(segment.Control1)
                    || !WithinSplineBounds(segment.Control2) || !WithinSplineBounds(segment.End))
                {
                    error = "A spline point exceeds the supported coordinate range.";
                    return false;
                }
                if (segment.Start == segment.End || segment.Start == segment.Control1 || segment.End == segment.Control2)
                {
                    error = "Each cubic span must have distinct endpoints and nonzero endpoint tangents.";
                    return false;
                }
                if (index > 0)
                {
                    var previous = segments[index - 1];
                    if (previous.End != segment.Start)
                    {
                        error = "Adjacent spline spans must share an identical knot.";
                        return false;
                    }
                    if (!SameForwardDirection(previous.End, previous.Control2, segment.Control1, segment.Start))
                    {
                        error = "Adjacent spline spans may form a corner, but their tangents must remain forward-facing at each knot.";
                        return false;
                    }
                }
            }

            var first = segments[0];
            if (!ParallelAndFacing(first.Control1, first.Start, fromNormalX, fromNormalY, positive: true))
            {
                error = "The source spline tangent must follow the source room wall's outward normal.";
                return false;
            }
            var last = segments[segments.Count - 1];
            if (!ParallelAndFacing(last.End, last.Control2, toNormalX, toNormalY, positive: false))
            {
                error = "The target spline tangent must approach opposite the target room wall's outward normal.";
                return false;
            }

            var centerline = new List<PointHalfCm> { start };
            foreach (var segment in segments)
            {
                if (!AppendFlattened(Fixed(segment.Start), Fixed(segment.Control1), Fixed(segment.Control2), Fixed(segment.End),
                    depth: 0, centerline, MaximumCenterlinePoints, out error)) return false;
            }
            RemoveConsecutiveDuplicates(centerline);
            if (centerline.Count < 2 || centerline.Count > MaximumCenterlinePoints)
            {
                error = $"Spline flattening must produce between 2 and {MaximumCenterlinePoints} centerline points.";
                return false;
            }
            if (HasSelfIntersection(centerline))
            {
                error = "Spline centerline segments may not cross or touch nonadjacent segments.";
                return false;
            }
            if (!HasSafeCurvature(centerline))
            {
                error = "Spline curvature is too tight for the supported corridor width.";
                return false;
            }

            if (!TryBuildSide(centerline, side: 1, fromDoor, toDoor, out var left, out error)
                || !TryBuildSide(centerline, side: -1, fromDoor, toDoor, out var right, out error)) return false;

            var boundary = left.Concat(right.AsEnumerable().Reverse()).ToArray();
            if (boundary.Length > DocumentLimits.MaxVerticesPerRing)
            {
                error = "Spline footprint exceeds the supported corridor polygon vertex limit.";
                return false;
            }
            var normalized = PolygonGeometry.Normalize(boundary);
            if (!PolygonGeometry.IsSimple(normalized))
            {
                error = "The swept spline footprint would self-intersect or exceed geometry limits.";
                return false;
            }
            polygon = normalized;
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or OverflowException or InvalidOperationException)
        {
            error = "Spline geometry is outside the supported deterministic range.";
            return false;
        }
    }

    /// <summary>
    /// Checks the durable spline shape needed for authoring without requiring a physically usable corridor footprint.
    /// Portal anchors remain fixed; tangent direction, curvature and intersections are physical diagnostics.
    /// </summary>
    public static bool TryValidateAuthoringStructure(DungeonDocument document, ConnectionModel connection,
        IReadOnlyList<CubicBezierSegment> segments, out string error)
    {
        error = string.Empty;
        if (segments == null || segments.Count == 0 || segments.Count > MaximumSpans)
        {
            error = $"A spline passage must contain between 1 and {MaximumSpans} cubic spans.";
            return false;
        }

        var corridors = document.Corridors.Where(item => item.ConnectionId == connection.Id).Take(2).ToArray();
        if (corridors.Length != 1)
        {
            error = "A spline requires exactly one physical corridor record.";
            return false;
        }
        var corridor = corridors[0];
        var fromDoor = document.Doors.SingleOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId);
        var toDoor = document.Doors.SingleOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId);
        if (fromDoor == null || toDoor == null
            || document.Doors.Count(door => door.CorridorId == corridor.Id) != 2
            || !document.Rooms.Any(room => room.Id == connection.FromRoomId)
            || !document.Rooms.Any(room => room.Id == connection.ToRoomId))
        {
            error = "A spline requires one owned portal at each existing endpoint room.";
            return false;
        }

        if (segments[0].Start != DoorCenter(fromDoor) || segments[^1].End != DoorCenter(toDoor))
        {
            error = "Spline portal endpoint anchors are fixed at the exact centers of their owned doors.";
            return false;
        }

        for (var index = 0; index < segments.Count; index++)
        {
            var segment = segments[index];
            if (!WithinSplineBounds(segment.Start) || !WithinSplineBounds(segment.Control1)
                || !WithinSplineBounds(segment.Control2) || !WithinSplineBounds(segment.End))
            {
                error = "A spline point exceeds the supported coordinate range.";
                return false;
            }
            if (segment.Start == segment.End)
            {
                error = "Every spline span must connect two distinct anchors.";
                return false;
            }
            if (index > 0 && segments[index - 1].End != segment.Start)
            {
                error = "Adjacent spline spans must share the same ordered anchor.";
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Moves an authored spline handle in half-centimeter units. Endpoint tangents are projected onto
    /// their fixed portal normals and paired handles at interior knots move together to preserve G1 continuity.
    /// </summary>
    public static bool TryMoveControlPoint(DungeonDocument document, ConnectionModel connection,
        IReadOnlyList<CubicBezierSegment> segments, int spanIndex, int controlPointIndex,
        int deltaX2, int deltaY2, out IReadOnlyList<CubicBezierSegment> movedSegments, out string error,
        bool breakTangent = false)
    {
        movedSegments = Array.Empty<CubicBezierSegment>();
        error = string.Empty;
        if (segments == null || segments.Count == 0 || segments.Count > MaximumSpans
            || spanIndex < 0 || spanIndex >= segments.Count || controlPointIndex is not (1 or 2))
        {
            error = "The selected spline control point no longer exists.";
            return false;
        }

        try
        {
            var next = segments.ToArray();
            var selected = next[spanIndex];
            var anchor = controlPointIndex == 1 ? selected.Start : selected.End;
            var original = controlPointIndex == 1 ? selected.Control1 : selected.Control2;
            var requested = new PointHalfCm(checked(original.X2 + deltaX2), checked(original.Y2 + deltaY2));

            if (spanIndex == 0 && controlPointIndex == 1
                || spanIndex == next.Length - 1 && controlPointIndex == 2)
            {
                var isSource = spanIndex == 0 && controlPointIndex == 1;
                var roomId = isSource ? connection.FromRoomId : connection.ToRoomId;
                var endpointDoor = document.Doors.SingleOrDefault(door =>
                    door.CorridorId == document.Corridors.Single(corridor => corridor.ConnectionId == connection.Id).Id
                    && door.RoomId == roomId);
                var room = document.Rooms.SingleOrDefault(item => item.Id == roomId);
                if (endpointDoor == null || room == null
                    || !TryGetOutwardNormal(room, endpointDoor, out var normalX, out var normalY))
                {
                    error = "The spline endpoint portal no longer has a supported room wall.";
                    return false;
                }
                if (!TryProjectOutwardHandle(anchor, requested, normalX, normalY, out requested))
                {
                    error = "Endpoint tangent handles must remain on and point outward from their portal wall.";
                    return false;
                }
            }

            if (!breakTangent && controlPointIndex == 1 && spanIndex > 0)
            {
                var knot = selected.Start;
                var tangentX = (long)requested.X2 - knot.X2;
                var tangentY = (long)requested.Y2 - knot.Y2;
                var previous = next[spanIndex - 1];
                var paired = new PointHalfCm(checked((int)(knot.X2 - tangentX)), checked((int)(knot.Y2 - tangentY)));
                next[spanIndex - 1] = new CubicBezierSegment(previous.Start, previous.Control1, paired, previous.End);
            }
            else if (!breakTangent && controlPointIndex == 2 && spanIndex < next.Length - 1)
            {
                var knot = selected.End;
                var tangentX = (long)knot.X2 - requested.X2;
                var tangentY = (long)knot.Y2 - requested.Y2;
                var following = next[spanIndex + 1];
                var paired = new PointHalfCm(checked((int)(knot.X2 + tangentX)), checked((int)(knot.Y2 + tangentY)));
                next[spanIndex + 1] = new CubicBezierSegment(following.Start, paired, following.Control2, following.End);
            }

            selected = controlPointIndex == 1
                ? new CubicBezierSegment(selected.Start, requested, selected.Control2, selected.End)
                : new CubicBezierSegment(selected.Start, selected.Control1, requested, selected.End);
            next[spanIndex] = selected;
            movedSegments = Array.AsReadOnly(next);
            return true;
        }
        catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
        {
            error = "The spline control movement exceeds the supported route bounds.";
            return false;
        }
    }

    /// <summary>
    /// Subdivides one cubic, preferring t=1/2. If half-grid quantization would exceed the
    /// supported centerline tolerance, a fixed sequence of nearby parameters is tried.
    /// </summary>
    public static bool TryInsertAnchor(IReadOnlyList<CubicBezierSegment> segments, int spanIndex,
        out IReadOnlyList<CubicBezierSegment> insertedSegments, out string error)
    {
        insertedSegments = Array.Empty<CubicBezierSegment>();
        error = string.Empty;
        if (segments == null || segments.Count == 0 || segments.Count >= MaximumSpans
            || spanIndex < 0 || spanIndex >= segments.Count)
        {
            error = segments != null && segments.Count >= MaximumSpans
                ? $"A spline passage supports at most {MaximumSpans} spans."
                : "Select an existing spline span before adding a control point.";
            return false;
        }

        var original = segments[spanIndex];
        var lastError = "Adding this point would change the curve by more than the supported 5 cm edit tolerance.";
        foreach (var (numerator, denominator) in AnchorSplitFractions)
        {
            try
            {
                if (!TrySplitAtParameter(original, numerator, denominator,
                        out var left, out var right, out var splitError))
                {
                    lastError = splitError;
                    continue;
                }
                var splitParameter = (double)numerator / denominator;
                if (!IsWithinSplitDeviation(original, left, right, splitParameter,
                        MaximumEditDeviationHalfUnits))
                {
                    lastError = "Adding this point would change the curve by more than the supported 5 cm edit tolerance.";
                    continue;
                }

                var next = new CubicBezierSegment[segments.Count + 1];
                for (var index = 0; index < spanIndex; index++) next[index] = segments[index];
                next[spanIndex] = left;
                next[spanIndex + 1] = right;
                for (var index = spanIndex + 1; index < segments.Count; index++) next[index + 1] = segments[index];
                insertedSegments = Array.AsReadOnly(next);
                return true;
            }
            catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
            {
                lastError = "The inserted spline point exceeds the supported route bounds.";
            }
        }
        error = lastError;
        return false;
    }

    private static bool TrySplitAtParameter(CubicBezierSegment original, int numerator, int denominator,
        out CubicBezierSegment left, out CubicBezierSegment right, out string error)
    {
        left = default;
        right = default;
        error = string.Empty;
        var p01 = Interpolate(original.Start, original.Control1, numerator, denominator);
        var p12 = Interpolate(original.Control1, original.Control2, numerator, denominator);
        var p23 = Interpolate(original.Control2, original.End, numerator, denominator);
        var p012 = Interpolate(p01, p12, numerator, denominator);
        var p123 = Interpolate(p12, p23, numerator, denominator);
        var knot = Interpolate(p012, p123, numerator, denominator);

        // Quantization may move the de Casteljau tangents by a grid unit. Reconcile their
        // lengths along one deterministic integer direction so schema-4 forward G1 stays exact.
        var tangentX = (long)p123.X2 - p012.X2;
        var tangentY = (long)p123.Y2 - p012.Y2;
        var divisor = GreatestCommonDivisor(Math.Abs(tangentX), Math.Abs(tangentY));
        if (divisor == 0)
        {
            error = "This span has no stable forward tangent at the proposed insertion point.";
            return false;
        }

        var unitX = tangentX / divisor;
        var unitY = tangentY / divisor;
        var incomingLength = Math.Max(1, RoundDivide((BigInteger)divisor * numerator, denominator));
        var outgoingLength = Math.Max(1, RoundDivide((BigInteger)divisor * (denominator - numerator), denominator));
        var incoming = new PointHalfCm(
            checked((int)(knot.X2 - unitX * incomingLength)),
            checked((int)(knot.Y2 - unitY * incomingLength)));
        var outgoing = new PointHalfCm(
            checked((int)(knot.X2 + unitX * outgoingLength)),
            checked((int)(knot.Y2 + unitY * outgoingLength)));
        if (knot == original.Start || knot == original.End || incoming == knot || outgoing == knot)
        {
            error = "This span is too small or degenerate to add another control point.";
            return false;
        }
        left = new CubicBezierSegment(original.Start, p01, incoming, knot);
        right = new CubicBezierSegment(knot, outgoing, p23, original.End);
        return true;
    }

    /// <summary>Moves an interior knot and both adjacent handles without changing tangent vectors.</summary>
    public static bool TryMoveAnchor(IReadOnlyList<CubicBezierSegment> segments, int anchorIndex,
        int deltaX2, int deltaY2, out IReadOnlyList<CubicBezierSegment> movedSegments, out string error)
    {
        movedSegments = Array.Empty<CubicBezierSegment>();
        error = string.Empty;
        if (segments == null || anchorIndex <= 0 || anchorIndex >= segments.Count
            || segments.Count > MaximumSpans)
        {
            error = "Only an interior spline anchor can move; portal endpoints stay fixed.";
            return false;
        }

        try
        {
            var next = segments.ToArray();
            var left = next[anchorIndex - 1];
            var right = next[anchorIndex];
            var moved = new PointHalfCm(checked(left.End.X2 + deltaX2), checked(left.End.Y2 + deltaY2));
            var movedLeftControl = new PointHalfCm(checked(left.Control2.X2 + deltaX2), checked(left.Control2.Y2 + deltaY2));
            var movedRightControl = new PointHalfCm(checked(right.Control1.X2 + deltaX2), checked(right.Control1.Y2 + deltaY2));
            next[anchorIndex - 1] = new CubicBezierSegment(left.Start, left.Control1, movedLeftControl, moved);
            next[anchorIndex] = new CubicBezierSegment(moved, movedRightControl, right.Control2, right.End);
            movedSegments = Array.AsReadOnly(next);
            return true;
        }
        catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
        {
            error = "The moved spline anchor exceeds the supported route bounds.";
            return false;
        }
    }

    /// <summary>
    /// Removes an interior knot by trying deterministic local inverse splits. The best bounded refit is used
    /// regardless of shape deviation; unrelated spans are copied exactly.
    /// </summary>
    public static bool TryDeleteAnchor(IReadOnlyList<CubicBezierSegment> segments, int anchorIndex,
        out IReadOnlyList<CubicBezierSegment> remainingSegments, out string error)
    {
        remainingSegments = Array.Empty<CubicBezierSegment>();
        error = string.Empty;
        if (segments == null || segments.Count < 2 || segments.Count > MaximumSpans
            || anchorIndex <= 0 || anchorIndex >= segments.Count)
        {
            error = "Select an interior spline point to remove; portal endpoints cannot be deleted.";
            return false;
        }

        var left = segments[anchorIndex - 1];
        var right = segments[anchorIndex];
        CubicBezierSegment? bestFit = null;
        var bestDeviation = double.PositiveInfinity;
        foreach (var (numerator, denominator) in AnchorSplitFractions)
        {
            try
            {
                var control1 = new PointHalfCm(
                    checked((int)RoundDivide((BigInteger)left.Control1.X2 * denominator
                        - (BigInteger)left.Start.X2 * (denominator - numerator), numerator)),
                    checked((int)RoundDivide((BigInteger)left.Control1.Y2 * denominator
                        - (BigInteger)left.Start.Y2 * (denominator - numerator), numerator)));
                var control2 = new PointHalfCm(
                    checked((int)RoundDivide((BigInteger)right.Control2.X2 * denominator
                        - (BigInteger)right.End.X2 * numerator, denominator - numerator)),
                    checked((int)RoundDivide((BigInteger)right.Control2.Y2 * denominator
                        - (BigInteger)right.End.Y2 * numerator, denominator - numerator)));
                var candidate = new CubicBezierSegment(left.Start, control1, control2, right.End);
                if (!WithinSplineBounds(control1) || !WithinSplineBounds(control2))
                {
                    continue;
                }
                var deviation = MaximumMergedDeviation(left, right, candidate,
                    (double)numerator / denominator);
                if (deviation < bestDeviation)
                {
                    bestFit = candidate;
                    bestDeviation = deviation;
                }
            }
            catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
            {
            }
        }

        if (bestFit is not CubicBezierSegment merged)
        {
            if (left.Start == right.End)
            {
                error = "Removing this point would collapse the route span to a single anchor.";
                return false;
            }
            try
            {
                var deltaX = (long)right.End.X2 - left.Start.X2;
                var deltaY = (long)right.End.Y2 - left.Start.Y2;
                var control1 = new PointHalfCm(checked(left.Start.X2 + (int)RoundDivide(deltaX, 3)),
                    checked(left.Start.Y2 + (int)RoundDivide(deltaY, 3)));
                var control2 = new PointHalfCm(checked(left.Start.X2 + (int)RoundDivide(deltaX * 2, 3)),
                    checked(left.Start.Y2 + (int)RoundDivide(deltaY * 2, 3)));
                if (!WithinSplineBounds(control1) || !WithinSplineBounds(control2))
                {
                    error = "The best-effort refitted spline controls exceed the supported route bounds.";
                    return false;
                }
                merged = new CubicBezierSegment(left.Start, control1, control2, right.End);
            }
            catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
            {
                error = "The best-effort refitted spline controls exceed the supported route bounds.";
                return false;
            }
        }

        var next = new CubicBezierSegment[segments.Count - 1];
        for (var index = 0; index < anchorIndex - 1; index++) next[index] = segments[index];
        next[anchorIndex - 1] = merged;
        for (var index = anchorIndex + 1; index < segments.Count; index++) next[index - 1] = segments[index];
        remainingSegments = Array.AsReadOnly(next);
        return true;
    }

    private const double MaximumEditDeviationHalfUnits = 10.0;

    private static bool IsWithinSplitDeviation(CubicBezierSegment original,
        CubicBezierSegment left, CubicBezierSegment right, double splitParameter, double tolerance)
    {
        for (var sample = 0; sample <= 64; sample++)
        {
            var parameter = sample / 64.0;
            var expected = Evaluate(original, parameter);
            var actual = parameter <= splitParameter
                ? Evaluate(left, parameter / splitParameter)
                : Evaluate(right, (parameter - splitParameter) / (1 - splitParameter));
            var dx = expected.X - actual.X;
            var dy = expected.Y - actual.Y;
            if (dx * dx + dy * dy > tolerance * tolerance) return false;
        }
        return true;
    }

    private static double MaximumMergedDeviation(CubicBezierSegment left,
        CubicBezierSegment right, CubicBezierSegment merged, double splitParameter)
    {
        var maximumSquared = 0d;
        for (var sample = 0; sample <= 64; sample++)
        {
            var parameter = sample / 64.0;
            var expected = parameter <= splitParameter
                ? Evaluate(left, parameter / splitParameter)
                : Evaluate(right, (parameter - splitParameter) / (1 - splitParameter));
            var actual = Evaluate(merged, parameter);
            var dx = expected.X - actual.X;
            var dy = expected.Y - actual.Y;
            maximumSquared = Math.Max(maximumSquared, dx * dx + dy * dy);
        }
        return Math.Sqrt(maximumSquared);
    }

    private static (double X, double Y) Evaluate(CubicBezierSegment segment, double t)
    {
        var inverse = 1 - t;
        var a = inverse * inverse * inverse;
        var b = 3 * inverse * inverse * t;
        var c = 3 * inverse * t * t;
        var d = t * t * t;
        return (a * segment.Start.X2 + b * segment.Control1.X2 + c * segment.Control2.X2 + d * segment.End.X2,
            a * segment.Start.Y2 + b * segment.Control1.Y2 + c * segment.Control2.Y2 + d * segment.End.Y2);
    }

    private static PointHalfCm Midpoint(PointHalfCm first, PointHalfCm second) => new(
        checked((int)RoundDivide((BigInteger)first.X2 + second.X2, 2)),
        checked((int)RoundDivide((BigInteger)first.Y2 + second.Y2, 2)));

    private static PointHalfCm Interpolate(PointHalfCm first, PointHalfCm second, int numerator, int denominator) => new(
        checked((int)RoundDivide((BigInteger)first.X2 * (denominator - numerator)
            + (BigInteger)second.X2 * numerator, denominator)),
        checked((int)RoundDivide((BigInteger)first.Y2 * (denominator - numerator)
            + (BigInteger)second.Y2 * numerator, denominator)));

    /// <summary>Adapts only the moved portal endpoint and its adjacent control, preserving the old tangent length.</summary>
    public static bool TryAdaptRelocatedPortal(DungeonDocument document, ConnectionModel connection,
        string movingDoorId, out IReadOnlyList<CubicBezierSegment> adaptedSegments,
        out PolygonCm polygon, out string error, int tangentScalePercent = 100)
    {
        adaptedSegments = Array.Empty<CubicBezierSegment>();
        polygon = new PolygonCm(Array.Empty<PointCm>());
        error = string.Empty;
        if (tangentScalePercent < 25 || tangentScalePercent > 300)
        {
            error = "The local portal-repair tangent scale is outside its supported bounds.";
            return false;
        }
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        var movingDoor = document.Doors.SingleOrDefault(item => item.Id == movingDoorId
            && corridor != null && item.CorridorId == corridor.Id);
        if (corridor?.Route.Mode != CorridorRouteMode.Spline || movingDoor == null
            || corridor.Route.SplineSegments.Count == 0)
        {
            error = "The selected spline portal or route no longer exists.";
            return false;
        }
        var isSource = movingDoor.RoomId == connection.FromRoomId;
        var isTarget = movingDoor.RoomId == connection.ToRoomId;
        var room = document.Rooms.SingleOrDefault(item => item.Id == movingDoor.RoomId);
        if ((!isSource && !isTarget) || room == null
            || !TryGetOutwardNormal(room, movingDoor, out var normalX, out var normalY))
        {
            error = "The relocated spline portal must remain on an endpoint room wall.";
            return false;
        }

        try
        {
            var next = corridor.Route.SplineSegments.ToArray();
            if (isSource)
            {
                var first = next[0];
                var oldX = (long)first.Control1.X2 - first.Start.X2;
                var oldY = (long)first.Control1.Y2 - first.Start.Y2;
                var oldLengthSquared = (BigInteger)oldX * oldX + (BigInteger)oldY * oldY;
                oldLengthSquared = oldLengthSquared * tangentScalePercent * tangentScalePercent / 10_000;
                var newStart = DoorCenter(movingDoor);
                if (!TryPointAlongNormal(newStart, normalX, normalY, oldLengthSquared, out var newControl1))
                {
                    error = "The source tangent could not be preserved on the relocated portal wall.";
                    return false;
                }
                next[0] = new CubicBezierSegment(newStart, newControl1, first.Control2, first.End);
            }
            else
            {
                var lastIndex = next.Length - 1;
                var last = next[lastIndex];
                var oldX = (long)last.Control2.X2 - last.End.X2;
                var oldY = (long)last.Control2.Y2 - last.End.Y2;
                var oldLengthSquared = (BigInteger)oldX * oldX + (BigInteger)oldY * oldY;
                oldLengthSquared = oldLengthSquared * tangentScalePercent * tangentScalePercent / 10_000;
                var newEnd = DoorCenter(movingDoor);
                if (!TryPointAlongNormal(newEnd, normalX, normalY, oldLengthSquared, out var newControl2))
                {
                    error = "The target tangent could not be preserved on the relocated portal wall.";
                    return false;
                }
                next[lastIndex] = new CubicBezierSegment(last.Start, last.Control1, newControl2, newEnd);
            }

            if (!TryMaterialize(document, connection, next, out polygon, out error)) return false;
            adaptedSegments = Array.AsReadOnly(next);
            return true;
        }
        catch (Exception exception) when (exception is OverflowException or InvalidOperationException)
        {
            error = "The relocated spline endpoint exceeds the supported route bounds.";
            return false;
        }
    }

    private static bool TryProjectOutwardHandle(PointHalfCm anchor, PointHalfCm requested,
        long normalX, long normalY, out PointHalfCm projected)
    {
        projected = default;
        var divisor = GreatestCommonDivisor(Math.Abs(normalX), Math.Abs(normalY));
        if (divisor == 0) return false;
        var unitX = normalX / divisor;
        var unitY = normalY / divisor;
        var denominator = (BigInteger)unitX * unitX + (BigInteger)unitY * unitY;
        var dx = (long)requested.X2 - anchor.X2;
        var dy = (long)requested.Y2 - anchor.Y2;
        var amount = RoundDivide((BigInteger)dx * unitX + (BigInteger)dy * unitY, denominator);
        if (amount <= 0) return false;
        var x = (long)anchor.X2 + amount * unitX;
        var y = (long)anchor.Y2 + amount * unitY;
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue) return false;
        projected = new PointHalfCm((int)x, (int)y);
        return true;
    }

    private static bool TryPointAlongNormal(PointHalfCm anchor, long normalX, long normalY,
        BigInteger desiredLengthSquared, out PointHalfCm point)
    {
        point = default;
        var divisor = GreatestCommonDivisor(Math.Abs(normalX), Math.Abs(normalY));
        if (divisor == 0 || desiredLengthSquared.Sign <= 0) return false;
        var unitX = normalX / divisor;
        var unitY = normalY / divisor;
        var unitLengthSquared = (BigInteger)unitX * unitX + (BigInteger)unitY * unitY;
        var ratio = desiredLengthSquared / unitLengthSquared;
        if (ratio < 0 || ratio > long.MaxValue) return false;
        var lower = Math.Max(1, IntegerSquareRoot((long)ratio));
        var upper = lower + 1;
        var lowerError = BigInteger.Abs((BigInteger)lower * lower * unitLengthSquared - desiredLengthSquared);
        var upperError = BigInteger.Abs((BigInteger)upper * upper * unitLengthSquared - desiredLengthSquared);
        var amount = lowerError <= upperError ? lower : upper;
        var x = (BigInteger)anchor.X2 + amount * unitX;
        var y = (BigInteger)anchor.Y2 + amount * unitY;
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue) return false;
        point = new PointHalfCm((int)x, (int)y);
        return true;
    }

    private static long GreatestCommonDivisor(long first, long second)
    {
        while (second != 0)
        {
            var remainder = first % second;
            first = second;
            second = remainder;
        }
        return first;
    }

    private static bool AppendFlattened(FixedPoint p0, FixedPoint p1, FixedPoint p2, FixedPoint p3,
        int depth, List<PointHalfCm> points, int maximumPointCount, out string error)
    {
        error = string.Empty;
        if (IsFlat(p0, p1, p2, p3))
        {
            var point = new PointHalfCm(ToHalfUnits(p3.X), ToHalfUnits(p3.Y));
            if (points.Count > 0 && points[^1] == point) return true;
            if (points.Count >= maximumPointCount)
            {
                error = $"Spline flattening exceeds the {maximumPointCount}-point limit.";
                return false;
            }
            points.Add(point);
            return true;
        }
        if (depth >= MaximumSubdivisionDepth)
        {
            error = $"Spline flattening did not meet the {FlatnessToleranceCm} cm tolerance within {MaximumSubdivisionDepth} subdivisions.";
            return false;
        }

        var p01 = Midpoint(p0, p1);
        var p12 = Midpoint(p1, p2);
        var p23 = Midpoint(p2, p3);
        var p012 = Midpoint(p01, p12);
        var p123 = Midpoint(p12, p23);
        var p0123 = Midpoint(p012, p123);
        return AppendFlattened(p0, p01, p012, p0123, depth + 1, points, maximumPointCount, out error)
            && AppendFlattened(p0123, p123, p23, p3, depth + 1, points, maximumPointCount, out error);
    }

    private static bool IsFlat(FixedPoint p0, FixedPoint p1, FixedPoint p2, FixedPoint p3)
    {
        var dx = (BigInteger)p3.X - p0.X;
        var dy = (BigInteger)p3.Y - p0.Y;
        var lengthSquared = dx * dx + dy * dy;
        if (lengthSquared.IsZero) return false;
        var toleranceSquared = (BigInteger)FlatnessToleranceFixed * FlatnessToleranceFixed;
        return ControlIsWithinChord(p0, p1, dx, dy, lengthSquared, toleranceSquared)
            && ControlIsWithinChord(p0, p2, dx, dy, lengthSquared, toleranceSquared);
    }

    private static bool ControlIsWithinChord(FixedPoint start, FixedPoint control, BigInteger dx,
        BigInteger dy, BigInteger lengthSquared, BigInteger toleranceSquared)
    {
        var qx = (BigInteger)control.X - start.X;
        var qy = (BigInteger)control.Y - start.Y;
        var projection = qx * dx + qy * dy;
        if (projection < 0 || projection > lengthSquared) return false;
        var cross = qx * dy - qy * dx;
        return cross * cross <= toleranceSquared * lengthSquared;
    }

    private static FixedPoint Midpoint(FixedPoint first, FixedPoint second) =>
        new(RoundDivide((BigInteger)first.X + second.X, 2), RoundDivide((BigInteger)first.Y + second.Y, 2));

    private static bool TryBuildSide(IReadOnlyList<PointHalfCm> centerline, int side,
        DoorModel fromDoor, DoorModel toDoor, out IReadOnlyList<PointCm> output, out string error)
    {
        output = Array.Empty<PointCm>();
        error = string.Empty;
        var sidePoints = new PointHalfCm[centerline.Count];
        for (var index = 1; index < centerline.Count - 1; index++)
        {
            var previous = centerline[index - 1];
            var current = centerline[index];
            var next = centerline[index + 1];
            if (!TryOffsetJoin(previous, current, next, side, out sidePoints[index], out error)) return false;
        }

        var firstDirection = Difference(centerline[1], centerline[0]);
        var lastDirection = Difference(centerline[^1], centerline[^2]);
        if (!TryPortalSides(centerline[0], firstDirection.X, firstDirection.Y, fromDoor, out sidePoints[0], out var rightStart)
            || !TryPortalSides(centerline[^1], lastDirection.X, lastDirection.Y, toDoor, out sidePoints[^1], out var rightEnd))
        {
            error = "Spline endpoint tangent could not be matched to the exact portal cap.";
            return false;
        }

        // TryPortalSides returns the left-side endpoint; reverse it for the right boundary.
        if (side < 0)
        {
            sidePoints[0] = rightStart;
            sidePoints[^1] = rightEnd;
        }

        var cmPoints = new PointCm[centerline.Count];
        for (var index = 0; index < centerline.Count; index++)
        {
            if (index == 0)
                cmPoints[index] = ToPointCm(sidePoints[index]);
            else if (index == centerline.Count - 1)
                cmPoints[index] = ToPointCm(sidePoints[index]);
            else
                cmPoints[index] = new PointCm(
                    RoundCoordinateOutward(sidePoints[index].X2, centerline[index].X2),
                    RoundCoordinateOutward(sidePoints[index].Y2, centerline[index].Y2));
            if (!PolygonGeometry.WithinBounds(cmPoints[index]))
            {
                error = "The swept spline footprint exceeds the supported coordinate range.";
                return false;
            }
        }

        output = Array.AsReadOnly(cmPoints);
        return true;
    }

    private static bool TryPortalSides(PointHalfCm center, long directionX, long directionY,
        DoorModel door, out PointHalfCm left, out PointHalfCm right)
    {
        var leftNormalX = -directionY;
        var leftNormalY = directionX;
        var aX = (long)door.A.X * 2 - center.X2;
        var aY = (long)door.A.Y * 2 - center.Y2;
        var side = leftNormalX * aX + leftNormalY * aY;
        if (side == 0)
        {
            left = default;
            right = default;
            return false;
        }

        var a = new PointHalfCm(checked(door.A.X * 2), checked(door.A.Y * 2));
        var b = new PointHalfCm(checked(door.B.X * 2), checked(door.B.Y * 2));
        left = side > 0 ? a : b;
        right = side > 0 ? b : a;
        return true;
    }

    private static bool TryOffsetJoin(PointHalfCm previous, PointHalfCm current, PointHalfCm next,
        int side, out PointHalfCm join, out string error)
    {
        error = string.Empty;
        var first = Difference(current, previous);
        var second = Difference(next, current);
        if (first.X == 0 && first.Y == 0 || second.X == 0 && second.Y == 0)
        {
            join = default;
            error = "Spline flattening produced a zero-length centerline segment.";
            return false;
        }

        var cross = Cross(first.X, first.Y, second.X, second.Y);
        var dot = Dot(first.X, first.Y, second.X, second.Y);
        if (cross == 0)
        {
            if (dot <= 0)
            {
                join = default;
                error = "Spline centerline reversals are not supported.";
                return false;
            }
            if (!TryOffsetPoint(current, first.X, first.Y, side, out join))
            {
                error = "Spline offset exceeds the supported integer range.";
                return false;
            }
            return true;
        }

        if (!TryOffsetPoint(current, first.X, first.Y, side, out var firstOffset)
            || !TryOffsetPoint(current, second.X, second.Y, side, out var secondOffset))
        {
            join = default;
            error = "Spline offset exceeds the supported integer range.";
            return false;
        }

        var denominator = new BigInteger(cross);
        var firstToSecondX = (BigInteger)secondOffset.X2 - firstOffset.X2;
        var firstToSecondY = (BigInteger)secondOffset.Y2 - firstOffset.Y2;
        var alongNumerator = firstToSecondX * second.Y - firstToSecondY * second.X;
        var xNumerator = (BigInteger)firstOffset.X2 * denominator + first.X * alongNumerator;
        var yNumerator = (BigInteger)firstOffset.Y2 * denominator + first.Y * alongNumerator;
        if (denominator.Sign < 0) { denominator = -denominator; xNumerator = -xNumerator; yNumerator = -yNumerator; }
        var x = RoundDivide(xNumerator, denominator);
        var y = RoundDivide(yNumerator, denominator);
        var deltaX = (BigInteger)x - current.X2;
        var deltaY = (BigInteger)y - current.Y2;
        if (deltaX * deltaX + deltaY * deltaY > (BigInteger)MaximumMiterUnits * MaximumMiterUnits)
        {
            join = default;
            error = "Spline curvature is too tight for the supported corridor width.";
            return false;
        }
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
        {
            join = default;
            error = "Spline offset exceeds the supported integer range.";
            return false;
        }
        join = new PointHalfCm((int)x, (int)y);
        return true;
    }

    private static bool TryOffsetPoint(PointHalfCm point, long dx, long dy, int side, out PointHalfCm offset)
    {
        var lengthSquared = checked(dx * dx + dy * dy);
        var length = IntegerSquareRoot(lengthSquared);
        if (length == 0) { offset = default; return false; }
        var normalX = side > 0 ? -dy : dy;
        var normalY = side > 0 ? dx : -dx;
        var x = (long)point.X2 + DivideAwayFromZero(normalX * HalfWidthUnits, length);
        var y = (long)point.Y2 + DivideAwayFromZero(normalY * HalfWidthUnits, length);
        if (x < int.MinValue || x > int.MaxValue || y < int.MinValue || y > int.MaxValue)
        { offset = default; return false; }
        offset = new PointHalfCm((int)x, (int)y);
        return true;
    }

    private static bool TryGetOutwardNormal(RoomModel room, DoorModel door, out long normalX, out long normalY)
    {
        for (var index = 0; index < room.Polygon.Vertices.Count; index++)
        {
            var start = room.Polygon.Vertices[index];
            var end = room.Polygon.Vertices[(index + 1) % room.Polygon.Vertices.Count];
            if (PolygonGeometry.Cross(start, end, door.A) != 0 || PolygonGeometry.Cross(start, end, door.B) != 0
                || !PolygonGeometry.OnSegment(start, end, door.A) || !PolygonGeometry.OnSegment(start, end, door.B)) continue;
            normalX = (long)end.Y - start.Y;
            normalY = (long)start.X - end.X;
            return true;
        }
        normalX = 0;
        normalY = 0;
        return false;
    }

    private static bool HasMinimumPortalWidth(DoorModel door)
    {
        var dx = (long)door.B.X - door.A.X;
        var dy = (long)door.B.Y - door.A.Y;
        return dx * dx + dy * dy >= (long)DocumentLimits.MinimumPassageWidthCm * DocumentLimits.MinimumPassageWidthCm;
    }

    private static bool ParallelAndFacing(PointHalfCm first, PointHalfCm second,
        long normalX, long normalY, bool positive)
    {
        var dx = (long)first.X2 - second.X2;
        var dy = (long)first.Y2 - second.Y2;
        if (Cross(dx, dy, normalX, normalY) != 0) return false;
        var dot = Dot(dx, dy, normalX, normalY);
        return positive ? dot > 0 : dot < 0;
    }

    private static bool SameForwardDirection(PointHalfCm previousEnd, PointHalfCm previousControl2,
        PointHalfCm nextControl1, PointHalfCm nextStart)
    {
        var firstX = (long)previousEnd.X2 - previousControl2.X2;
        var firstY = (long)previousEnd.Y2 - previousControl2.Y2;
        var secondX = (long)nextControl1.X2 - nextStart.X2;
        var secondY = (long)nextControl1.Y2 - nextStart.Y2;
        return Dot(firstX, firstY, secondX, secondY) >= 0;
    }

    private static bool HasSelfIntersection(IReadOnlyList<PointHalfCm> points)
    {
        for (var first = 0; first + 1 < points.Count; first++)
        for (var second = first + 2; second + 1 < points.Count; second++)
            if (SegmentsIntersect(points[first], points[first + 1], points[second], points[second + 1])) return true;
        return false;
    }

    private static bool HasSafeCurvature(IReadOnlyList<PointHalfCm> points)
    {
        for (var index = 1; index < points.Count - 1; index++)
        {
            var incoming = Difference(points[index], points[index - 1]);
            var outgoing = Difference(points[index + 1], points[index]);
            var doubledArea = Math.Abs(Cross(incoming.X, incoming.Y, outgoing.X, outgoing.Y));
            if (doubledArea == 0) continue;

            var incomingLength = IntegerSquareRoot(checked(incoming.X * incoming.X + incoming.Y * incoming.Y));
            var outgoingLength = IntegerSquareRoot(checked(outgoing.X * outgoing.X + outgoing.Y * outgoing.Y));
            var chordX = checked(incoming.X + outgoing.X);
            var chordY = checked(incoming.Y + outgoing.Y);
            var chordLength = IntegerSquareRoot(checked(chordX * chordX + chordY * chordY));
            var radiusNumerator = (BigInteger)incomingLength * outgoingLength * chordLength;
            var radiusDenominator = 2 * (BigInteger)doubledArea;
            if (radiusNumerator < MinimumCurvatureRadiusUnits * radiusDenominator) return false;
        }
        return true;
    }

    private static bool SegmentsIntersect(PointHalfCm a, PointHalfCm b, PointHalfCm c, PointHalfCm d)
    {
        var abC = Cross(a, b, c);
        var abD = Cross(a, b, d);
        var cdA = Cross(c, d, a);
        var cdB = Cross(c, d, b);
        if ((abC > 0 && abD < 0 || abC < 0 && abD > 0)
            && (cdA > 0 && cdB < 0 || cdA < 0 && cdB > 0)) return true;
        return abC == 0 && OnSegment(a, b, c) || abD == 0 && OnSegment(a, b, d)
            || cdA == 0 && OnSegment(c, d, a) || cdB == 0 && OnSegment(c, d, b);
    }

    private static long Cross(PointHalfCm a, PointHalfCm b, PointHalfCm c) =>
        Cross((long)b.X2 - a.X2, (long)b.Y2 - a.Y2, (long)c.X2 - a.X2, (long)c.Y2 - a.Y2);

    private static long Cross(long ax, long ay, long bx, long by) => checked(ax * by - ay * bx);
    private static long Dot(long ax, long ay, long bx, long by) => checked(ax * bx + ay * by);

    private static bool OnSegment(PointHalfCm a, PointHalfCm b, PointHalfCm p) =>
        Cross(a, b, p) == 0 && p.X2 >= Math.Min(a.X2, b.X2) && p.X2 <= Math.Max(a.X2, b.X2)
        && p.Y2 >= Math.Min(a.Y2, b.Y2) && p.Y2 <= Math.Max(a.Y2, b.Y2);

    private static PointHalfCm DoorCenter(DoorModel door) => new(
        checked(door.A.X + door.B.X), checked(door.A.Y + door.B.Y));

    private static bool WithinSplineBounds(PointHalfCm point) =>
        Math.Abs((long)point.X2) <= 2L * DocumentLimits.MaxCoordinateCm
        && Math.Abs((long)point.Y2) <= 2L * DocumentLimits.MaxCoordinateCm;

    private static FixedPoint Fixed(PointHalfCm point) =>
        new((long)point.X2 * FixedScale, (long)point.Y2 * FixedScale);

    private static int ToHalfUnits(long fixedValue)
    {
        var rounded = RoundDivide(fixedValue, FixedScale);
        if (rounded < int.MinValue || rounded > int.MaxValue) throw new OverflowException();
        return (int)rounded;
    }

    private static PointCm ToPointCm(PointHalfCm point) =>
        new(RoundCoordinateOutward(point.X2, point.X2), RoundCoordinateOutward(point.Y2, point.Y2));

    private static int RoundCoordinateOutward(int value2, int center2)
    {
        var value = (long)value2;
        if (value2 > center2) return checked((int)(value >= 0 ? (value + 1) / 2 : value / 2));
        if (value2 < center2) return checked((int)(value >= 0 ? value / 2 : (value - 1) / 2));
        return checked((int)(value >= 0 ? (value + 1) / 2 : (value - 1) / 2));
    }

    private static void RemoveConsecutiveDuplicates(List<PointHalfCm> points)
    {
        for (var index = points.Count - 1; index > 0; index--)
            if (points[index] == points[index - 1]) points.RemoveAt(index);
    }

    private static (long X, long Y) Difference(PointHalfCm first, PointHalfCm second) =>
        ((long)first.X2 - second.X2, (long)first.Y2 - second.Y2);

    private static long IntegerSquareRoot(long value)
    {
        if (value < 0) throw new ArgumentOutOfRangeException(nameof(value));
        ulong remainder = (ulong)value;
        ulong result = 0;
        ulong bit = 1UL << 62;
        while (bit > remainder) bit >>= 2;
        while (bit != 0)
        {
            if (remainder >= result + bit)
            {
                remainder -= result + bit;
                result = (result >> 1) + bit;
            }
            else result >>= 1;
            bit >>= 2;
        }
        if (result > long.MaxValue) throw new OverflowException();
        return (long)result;
    }

    private static long DivideAwayFromZero(long numerator, long denominator)
    {
        if (denominator <= 0) throw new ArgumentOutOfRangeException(nameof(denominator));
        if (numerator > 0) return checked((numerator + denominator - 1) / denominator);
        if (numerator < 0) return checked(-((-numerator + denominator - 1) / denominator));
        return 0;
    }

    private static long RoundDivide(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new DivideByZeroException();
        if (denominator.Sign < 0) { numerator = -numerator; denominator = -denominator; }
        var sign = numerator.Sign;
        var absolute = BigInteger.Abs(numerator);
        var quotient = BigInteger.DivRem(absolute, denominator, out var remainder);
        if (remainder * 2 >= denominator) quotient++;
        var result = sign < 0 ? -quotient : quotient;
        if (result < long.MinValue || result > long.MaxValue) throw new OverflowException();
        return (long)result;
    }
}
