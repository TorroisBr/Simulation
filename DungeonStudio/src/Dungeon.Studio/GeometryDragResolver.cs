using Dungeon.Core;

namespace Dungeon.Studio;

internal sealed record GeometryDragPreview(
    long BaseRevision,
    EditorCommand? Command,
    DungeonDocument Candidate,
    MapScene Scene,
    bool IsConstrained,
    bool IsBlocked,
    bool IsNoOp,
    bool PassageGeometryChanged,
    string Message,
    IReadOnlyList<Diagnostic> Diagnostics);

/// <summary>Bounds a pointer gesture to the closest valid point on its direct drag path.</summary>
internal static class GeometryDragResolver
{
    private const int SampleSpacingCm = 50;
    private const int MaximumSamples = 512;
    private const int FractionScale = 1_000_000;
    private const int BinarySearchIterations = 20;

    public static GeometryDragPreview Resolve(DungeonDocument document, long revision, EditorCommand requested)
    {
        var maxDelta = MaximumDelta(document, requested);
        if (maxDelta == 0)
        {
            var unchanged = EditorCommandPreview.Apply(document, requested);
            var candidate = unchanged.Success && unchanged.Value != null ? unchanged.Value : document;
            if (unchanged.Success && unchanged.Value != null && SameGeometry(document, unchanged.Value))
                return Create(revision, null, document, document, constrained: false, blocked: false,
                    Array.Empty<Diagnostic>(), isNoOp: true);
            return Create(revision, unchanged.Success ? requested : null, document, candidate,
                constrained: false, blocked: !unchanged.Success, unchanged.Diagnostics);
        }

        var samples = checked((int)Math.Ceiling(maxDelta / (double)SampleSpacingCm));
        if (samples > MaximumSamples)
            return Create(revision, null, document, document, constrained: true, blocked: true,
                new[] { new Diagnostic("edit.drag-limit", "geometry", "Drag distance exceeds the bounded safe geometry preview. Pan or zoom and move in shorter steps.") });

        var bestFraction = 0;
        var bestDocument = document;
        for (var sample = 1; sample <= samples; sample++)
        {
            var fraction = (int)((long)sample * FractionScale / samples);
            var command = AtFraction(document, requested, fraction);
            var attempt = EditorCommandPreview.Apply(document, command);
            if (attempt.Success && attempt.Value != null)
            {
                bestFraction = fraction;
                bestDocument = attempt.Value;
                continue;
            }

            var low = bestFraction;
            var high = fraction;
            var rejection = attempt.Diagnostics;
            for (var iteration = 0; iteration < BinarySearchIterations && high - low > 1; iteration++)
            {
                var middle = low + (high - low) / 2;
                var middleCommand = AtFraction(document, requested, middle);
                var middleAttempt = EditorCommandPreview.Apply(document, middleCommand);
                if (middleAttempt.Success && middleAttempt.Value != null)
                {
                    low = middle;
                    bestDocument = middleAttempt.Value;
                }
                else
                {
                    high = middle;
                    if (middleAttempt.Diagnostics.Count > 0) rejection = middleAttempt.Diagnostics;
                }
            }

            if (low == 0)
                return Create(revision, null, document, document, constrained: true, blocked: true, rejection);

            var closest = AtFraction(document, requested, low);
            var closestAttempt = EditorCommandPreview.Apply(document, closest);
            if (!closestAttempt.Success || closestAttempt.Value == null)
                return Create(revision, null, document, document, constrained: true, blocked: true, rejection);
            if (SameGeometry(document, closestAttempt.Value))
                return Create(revision, null, document, document, constrained: true, blocked: false,
                    rejection, isNoOp: true);
            return Create(revision, closest, document, closestAttempt.Value, constrained: true,
                blocked: false, rejection);
        }

        return Create(revision, requested, document, bestDocument, constrained: false,
            blocked: false, Array.Empty<Diagnostic>());
    }

    private static GeometryDragPreview Create(long revision, EditorCommand? command, DungeonDocument original,
        DungeonDocument candidate, bool constrained, bool blocked, IReadOnlyList<Diagnostic> diagnostics,
        bool isNoOp = false)
    {
        var passagesChanged = !SameCorridors(original, candidate) || !SameDoors(original, candidate);
        var majorSplineRepair = IsMajorSplineRouteRepair(original, candidate, command);
        var message = isNoOp
            ? "No geometry changed; the document remains unchanged."
            : blocked
            ? "Movement is blocked by the physical geometry rules; the map remains unchanged."
            : majorSplineRepair
                ? "A wider spline route repair is previewed because the nearby curve could not reach the moved portal. Release to accept it; press Escape to cancel. Distant spline controls may change."
            : constrained
                ? "Geometry limit reached: " + (diagnostics.Count > 0
                    ? UserExplanation(diagnostics[0])
                    : "This movement conflicts with a room or attached passage.")
                    + " Preview shows the closest valid position."
                : passagesChanged
                    ? "Passage geometry shown in the preview will move with this edit."
                    : "Preview shows valid geometry; release to apply.";
        if (diagnostics.Count > 0 && blocked)
            message = "Movement is blocked by the physical geometry rules; the map remains unchanged. "
                + UserExplanation(diagnostics[0]);
        return new GeometryDragPreview(revision, command, candidate, DungeonSceneBuilder.Build(candidate),
            constrained, blocked, isNoOp, passagesChanged, message, Array.AsReadOnly(diagnostics.ToArray()));
    }

    private static bool IsMajorSplineRouteRepair(DungeonDocument original, DungeonDocument candidate,
        EditorCommand? command)
    {
        if (command is not RelocatePortalCommand relocation) return false;
        var previous = original.Corridors.SingleOrDefault(item => item.ConnectionId == relocation.ConnectionId);
        var updated = candidate.Corridors.SingleOrDefault(item => item.ConnectionId == relocation.ConnectionId);
        if (previous?.Route.Mode != CorridorRouteMode.Spline || updated?.Route.Mode != CorridorRouteMode.Spline)
            return false;
        var before = previous.Route.SplineSegments;
        var after = updated.Route.SplineSegments;
        if (before.Count != after.Count) return true;
        var connection = original.Connections.SingleOrDefault(item => item.Id == relocation.ConnectionId);
        var door = original.Doors.SingleOrDefault(item => item.Id == relocation.DoorId);
        if (connection == null || door == null) return true;
        var movedSource = door.RoomId == connection.FromRoomId;
        for (var index = 0; index < before.Count; index++)
        {
            var oldSpan = before[index];
            var newSpan = after[index];
            if (!(movedSource && index == 0) && oldSpan.Start != newSpan.Start) return true;
            if (!(movedSource && index == 0) && oldSpan.Control1 != newSpan.Control1) return true;
            if (!(!movedSource && index == before.Count - 1) && oldSpan.Control2 != newSpan.Control2) return true;
            if (!(!movedSource && index == before.Count - 1) && oldSpan.End != newSpan.End) return true;
        }
        return false;
    }

    private static bool SameGeometry(DungeonDocument left, DungeonDocument right) =>
        left.Rooms.Count == right.Rooms.Count && left.Rooms.All(room =>
            right.Rooms.SingleOrDefault(item => item.Id == room.Id) is { } other
            && room.Polygon.Vertices.SequenceEqual(other.Polygon.Vertices))
        && SameCorridors(left, right)
        && SameDoors(left, right);

    private static int MaximumDelta(DungeonDocument document, EditorCommand command)
    {
        var delta = command switch
        {
            MoveRoomCommand move => Math.Max(Math.Abs((long)move.DeltaX), Math.Abs((long)move.DeltaY)),
            MoveDoorCommand move => Math.Max(Math.Abs((long)move.DeltaX), Math.Abs((long)move.DeltaY)),
            RelocatePortalCommand => 0, // Portal wall snapping is discrete; validate the final routed candidate atomically.
            MoveCorridorSegmentCommand move => Math.Max(Math.Abs((long)move.DeltaX), Math.Abs((long)move.DeltaY)),
            MoveSplineControlPointCommand move => (Math.Max(Math.Abs((long)move.DeltaX2), Math.Abs((long)move.DeltaY2)) + 1) / 2,
            EditRoomVerticesCommand edit => VertexDelta(document, edit.RoomId, edit.Polygon),
            ResizeRoomCommand resize => PolygonDelta(document, resize.RoomId, resize.Polygon),
            _ => 0
        };
        return checked((int)Math.Min(int.MaxValue, delta));
    }

    private static long VertexDelta(DungeonDocument document, string roomId, PolygonCm target)
    {
        var room = document.Rooms.SingleOrDefault(item => item.Id == roomId);
        if (room == null || room.Polygon.Vertices.Count != target.Vertices.Count) return 0;
        var changed = Enumerable.Range(0, target.Vertices.Count)
            .Where(index => room.Polygon.Vertices[index] != target.Vertices[index]).ToArray();
        if (changed.Length != 1) return 0;
        var before = room.Polygon.Vertices[changed[0]];
        var after = target.Vertices[changed[0]];
        return Math.Max(Math.Abs((long)after.X - before.X), Math.Abs((long)after.Y - before.Y));
    }

    private static long PolygonDelta(DungeonDocument document, string roomId, PolygonCm target)
    {
        var room = document.Rooms.SingleOrDefault(item => item.Id == roomId);
        if (room == null || room.Polygon.Vertices.Count != target.Vertices.Count) return 0;
        return Enumerable.Range(0, target.Vertices.Count)
            .Select(index => Math.Max(Math.Abs((long)target.Vertices[index].X - room.Polygon.Vertices[index].X),
                Math.Abs((long)target.Vertices[index].Y - room.Polygon.Vertices[index].Y)))
            .DefaultIfEmpty(0).Max();
    }

    private static EditorCommand AtFraction(DungeonDocument document, EditorCommand command, int fraction)
    {
        static int Interpolate(int start, int end, int amount)
        {
            var product = (long)(end - (long)start) * amount;
            var offset = product >= 0
                ? (product + FractionScale / 2) / FractionScale
                : (product - FractionScale / 2) / FractionScale;
            return checked(start + (int)offset);
        }

        return command switch
        {
            MoveRoomCommand move => new MoveRoomCommand(move.RoomId,
                Interpolate(0, move.DeltaX, fraction), Interpolate(0, move.DeltaY, fraction)),
            MoveDoorCommand move => new MoveDoorCommand(move.ConnectionId, move.DoorId,
                Interpolate(0, move.DeltaX, fraction), Interpolate(0, move.DeltaY, fraction)),
            MoveCorridorSegmentCommand move => new MoveCorridorSegmentCommand(move.ConnectionId, move.SegmentIndex,
                Interpolate(0, move.DeltaX, fraction), Interpolate(0, move.DeltaY, fraction)),
            MoveSplineControlPointCommand move => new MoveSplineControlPointCommand(move.ConnectionId,
                move.SpanIndex, move.ControlPointIndex,
                Interpolate(0, move.DeltaX2, fraction), Interpolate(0, move.DeltaY2, fraction)),
            EditRoomVerticesCommand edit => InterpolateVertex(document, edit, fraction, Interpolate),
            ResizeRoomCommand resize => InterpolatePolygon(document, resize.RoomId, resize.Polygon, fraction,
                (start, end, amount) => new PointCm(Interpolate(start.X, end.X, amount), Interpolate(start.Y, end.Y, amount)),
                polygon => new ResizeRoomCommand(resize.RoomId, polygon)),
            _ => command
        };
    }

    private static EditorCommand InterpolateVertex(DungeonDocument document, EditRoomVerticesCommand command,
        int fraction, Func<int, int, int, int> interpolate)
    {
        var room = document.Rooms.Single(item => item.Id == command.RoomId);
        var vertices = command.Polygon.Vertices.ToArray();
        for (var index = 0; index < vertices.Length; index++)
        {
            if (vertices[index] == room.Polygon.Vertices[index]) continue;
            vertices[index] = new PointCm(
                interpolate(room.Polygon.Vertices[index].X, vertices[index].X, fraction),
                interpolate(room.Polygon.Vertices[index].Y, vertices[index].Y, fraction));
        }
        return new EditRoomVerticesCommand(command.RoomId, new PolygonCm(vertices));
    }

    private static EditorCommand InterpolatePolygon(DungeonDocument document, string roomId, PolygonCm target,
        int fraction, Func<PointCm, PointCm, int, PointCm> interpolate, Func<PolygonCm, EditorCommand> create)
    {
        var room = document.Rooms.Single(item => item.Id == roomId);
        var vertices = Enumerable.Range(0, target.Vertices.Count)
            .Select(index => interpolate(room.Polygon.Vertices[index], target.Vertices[index], fraction));
        return create(new PolygonCm(vertices));
    }

    private static bool SameCorridors(DungeonDocument left, DungeonDocument right) =>
        left.Corridors.Count == right.Corridors.Count && left.Corridors.All(corridor =>
            right.Corridors.SingleOrDefault(item => item.Id == corridor.Id) is { } other
            && corridor.Polygon.Vertices.SequenceEqual(other.Polygon.Vertices)
            && corridor.Route.Mode == other.Route.Mode
            && corridor.Route.Bends.SequenceEqual(other.Route.Bends)
            && corridor.Route.SplineSegments.SequenceEqual(other.Route.SplineSegments));

    private static bool SameDoors(DungeonDocument left, DungeonDocument right) =>
        left.Doors.Count == right.Doors.Count && left.Doors.All(door =>
            right.Doors.SingleOrDefault(item => item.Id == door.Id) is { } other
            && door.A == other.A && door.B == other.B);

    private static string UserExplanation(Diagnostic diagnostic) => diagnostic.Code switch
    {
        "edit.drag-limit" => "This drag is longer than the safe preview limit. Move it in shorter steps.",
        "geometry.rooms-touch" => "Rooms must not overlap or touch.",
        "geometry.false-contact" => "Passages must meet rooms only through valid door openings.",
        "geometry.corridors-touch" => "Passages must not overlap or touch.",
        "door.boundary" => "The door opening must remain on the room wall and passage end.",
        "polygon.simple" or "geometry.invalid" => "The room outline must remain a valid simple polygon.",
        "route.manual-relocation" => "The manually edited path cannot reach this portal without replacing its saved route. The original passage is unchanged; edit the route or choose another wall.",
        "route.fixed-relocation" => "This fixed corridor cannot be adapted to the relocated portal while preserving its current path. Its geometry is unchanged.",
        _ => "The edit must preserve valid rooms, doors and corridors."
    };
}
