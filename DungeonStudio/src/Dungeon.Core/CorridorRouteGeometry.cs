namespace Dungeon.Core;

/// <summary>Materializes and resolves the editable orthogonal centerline for one connection.</summary>
public static class CorridorRouteGeometry
{
    public const int MaximumBends = 80;

    public static bool TryGetCenterLine(DungeonDocument document, ConnectionModel connection,
        out IReadOnlyList<PointCm> centerLine)
    {
        centerLine = Array.Empty<PointCm>();
        var matchingCorridors = document.Corridors.Where(item => item.ConnectionId == connection.Id).Take(2).ToArray();
        if (matchingCorridors.Length != 1) return false;
        var corridor = matchingCorridors[0];
        if (corridor.Route.Mode == CorridorRouteMode.Spline) return false;
        var fromDoors = document.Doors.Where(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId).Take(2).ToArray();
        var toDoors = document.Doors.Where(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId).Take(2).ToArray();
        if (fromDoors.Length != 1 || toDoors.Length != 1) return false;
        var fromDoor = fromDoors[0];
        var toDoor = toDoors[0];
        var start = Midpoint(fromDoor.A, fromDoor.B);
        var end = Midpoint(toDoor.A, toDoor.B);

        if (corridor.Route.Mode == CorridorRouteMode.Manual
            || corridor.Route.Mode == CorridorRouteMode.Automatic && corridor.Route.Bends.Count > 0)
        {
            centerLine = Array.AsReadOnly(new[] { start }.Concat(corridor.Route.Bends).Append(end).ToArray());
            return true;
        }

        var roomA = document.Rooms.FirstOrDefault(room => room.Id == connection.FromRoomId);
        var roomB = document.Rooms.FirstOrDefault(room => room.Id == connection.ToRoomId);
        if (roomA == null || roomB == null) return false;
        if (start.X == end.X || start.Y == end.Y)
        {
            var straightLine = new[] { start, end };
            var straightFootprint = OrthogonalPassageRouter.BuildBufferedPolygon(straightLine);
            if (straightFootprint != null && straightFootprint.Vertices.SequenceEqual(corridor.Polygon.Vertices))
            {
                centerLine = straightLine;
                return true;
            }
        }
        foreach (var route in DirectPassageRouter.FindCandidates(roomA, roomB))
        {
            if (!route.CorridorPolygon.Vertices.SequenceEqual(corridor.Polygon.Vertices)) continue;
            if (Ordered(route.RoomADoorA, route.RoomADoorB) != Ordered(fromDoor.A, fromDoor.B)
                || Ordered(route.RoomBDoorA, route.RoomBDoorB) != Ordered(toDoor.A, toDoor.B)) continue;
            centerLine = route.CenterLine;
            return true;
        }

        var routeDocument = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            new[] { connection }, new[] { corridor }, document.Doors.Where(door => door.CorridorId == corridor.Id),
            document.SchemaVersion, document.GeometryProfile, document.DocumentState);
        var ignored = new HashSet<string>(StringComparer.Ordinal) { connection.Id };
        foreach (var route in OrthogonalPassageRouter.FindCandidates(routeDocument, roomA, roomB, ignored))
        {
            if (!route.CorridorPolygon.Vertices.SequenceEqual(corridor.Polygon.Vertices)) continue;
            if (Ordered(route.RoomADoorA, route.RoomADoorB) != Ordered(fromDoor.A, fromDoor.B)
                || Ordered(route.RoomBDoorA, route.RoomBDoorB) != Ordered(toDoor.A, toDoor.B)) continue;
            centerLine = route.CenterLine;
            return true;
        }
        return false;
    }

    /// <summary>Finds a deterministic orthogonal route that keeps the current spline's portal segments.</summary>
    public static bool TryFindOrthogonalPathForExistingPortals(DungeonDocument document,
        ConnectionModel connection, out IReadOnlyList<PointCm> centerLine)
    {
        var candidates = FindOrthogonalPathCandidatesForExistingPortals(document, connection);
        centerLine = candidates.FirstOrDefault() ?? Array.Empty<PointCm>();
        return candidates.Count > 0;
    }

    /// <summary>Returns a small deterministic set of fixed-portal paths with progressively wider obstacle clearance.</summary>
    public static IReadOnlyList<IReadOnlyList<PointCm>> FindOrthogonalPathCandidatesForExistingPortals(
        DungeonDocument document, ConnectionModel connection)
    {
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        if (corridor?.Route.Mode != CorridorRouteMode.Spline)
            return TryGetCenterLine(document, connection, out var existingCenterLine)
                ? new[] { existingCenterLine }
                : Array.Empty<IReadOnlyList<PointCm>>();
        var fromDoor = document.Doors.SingleOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId);
        var toDoor = document.Doors.SingleOrDefault(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId);
        var fromRoom = document.Rooms.SingleOrDefault(room => room.Id == connection.FromRoomId);
        var toRoom = document.Rooms.SingleOrDefault(room => room.Id == connection.ToRoomId);
        if (fromDoor == null || toDoor == null || fromRoom == null || toRoom == null)
            return Array.Empty<IReadOnlyList<PointCm>>();

        var ignored = new HashSet<string>(StringComparer.Ordinal) { connection.Id };
        var fromPortal = new DoorSegmentGeometry(fromRoom.Id, fromDoor.A, fromDoor.B);
        var toPortal = new DoorSegmentGeometry(toRoom.Id, toDoor.A, toDoor.B);
        var candidates = new List<IReadOnlyList<PointCm>>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var additionalClearance in new[] { 0, 125, 250, 375, 500 })
        {
            var routes = OrthogonalPassageRouter.FindRouteBetweenPortals(document, fromRoom, fromPortal,
                toRoom, toPortal, ignored, additionalClearance);
            foreach (var route in routes)
            {
                var key = string.Join(";", route.CenterLine.Select(point => point.X + "," + point.Y));
                if (seen.Add(key)) candidates.Add(route.CenterLine);
            }
        }
        return Array.AsReadOnly(candidates.ToArray());
    }

    public static bool TryMaterialize(DungeonDocument document, ConnectionModel connection,
        IReadOnlyList<PointCm> bends, out PolygonCm polygon, out string error,
        bool allowSplineRouteReplacement = false)
    {
        polygon = new PolygonCm(Array.Empty<PointCm>());
        error = string.Empty;
        var existingCorridors = document.Corridors.Where(item => item.ConnectionId == connection.Id).Take(2).ToArray();
        if (!allowSplineRouteReplacement && existingCorridors.Length == 1 && existingCorridors[0].Route.Mode == CorridorRouteMode.Spline)
        {
            error = "This passage has an authored spline. Use the spline route command instead of orthogonal bend editing.";
            return false;
        }
        if (bends.Count > MaximumBends)
        {
            error = $"A passage path can contain at most {MaximumBends} interior control points.";
            return false;
        }
        var matchingCorridors = document.Corridors.Where(item => item.ConnectionId == connection.Id).Take(2).ToArray();
        if (matchingCorridors.Length != 1)
        { error = "Connection must have exactly one physical corridor before its route can be edited."; return false; }
        var corridor = matchingCorridors[0];
        var fromDoors = document.Doors.Where(door => door.CorridorId == corridor.Id && door.RoomId == connection.FromRoomId).Take(2).ToArray();
        var toDoors = document.Doors.Where(door => door.CorridorId == corridor.Id && door.RoomId == connection.ToRoomId).Take(2).ToArray();
        if (fromDoors.Length != 1 || toDoors.Length != 1)
        { error = "Connection must have exactly one valid door at each endpoint."; return false; }
        var fromDoor = fromDoors[0];
        var toDoor = toDoors[0];
        var points = new[] { Midpoint(fromDoor.A, fromDoor.B) }.Concat(bends).Append(Midpoint(toDoor.A, toDoor.B)).ToArray();
        if (points.Length < 2 || points.Length - 1 > MaximumBends + 1)
        { error = "Passage path exceeds the supported segment count."; return false; }
        for (var index = 0; index < points.Length; index++)
        {
            if (!PolygonGeometry.WithinBounds(points[index])) { error = "A passage control point exceeds the supported coordinate range."; return false; }
            if (index > 0 && points[index] == points[index - 1]) { error = "Consecutive passage control points must be distinct."; return false; }
            if (index > 0 && points[index].X != points[index - 1].X && points[index].Y != points[index - 1].Y)
            { error = "Passage segments must remain horizontal or vertical."; return false; }
        }
        for (var first = 0; first + 1 < points.Length; first++)
        for (var second = first + 2; second + 1 < points.Length; second++)
            if (PolygonGeometry.SegmentsIntersect(points[first], points[first + 1], points[second], points[second + 1]))
            { error = "Passage centerline segments may not cross or touch nonadjacent segments."; return false; }

        var footprint = OrthogonalPassageRouter.BuildBufferedPolygon(points);
        if (footprint == null || !PolygonGeometry.IsSimple(footprint))
        { error = "The 200 cm passage footprint would self-intersect or exceed geometry limits."; return false; }
        polygon = footprint;
        return true;
    }

    private static PointCm Midpoint(PointCm a, PointCm b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);

    private static (PointCm A, PointCm B) Ordered(PointCm a, PointCm b) =>
        a.CompareTo(b) <= 0 ? (a, b) : (b, a);
}
