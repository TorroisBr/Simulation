namespace Dungeon.Core;

public static class EditorIdentity
{
    public static string NewOpaqueId(string kind) => kind + "-v1-" + Guid.NewGuid().ToString("N");
}

public sealed class CreateRoomCommand : EditorCommand
{
    public string RoomId { get; }
    public PolygonCm Polygon { get; }
    public string Label { get; }

    public CreateRoomCommand(PolygonCm polygon, string label = "New room")
        : this(EditorIdentity.NewOpaqueId("room"), polygon, label) { }

    public CreateRoomCommand(string roomId, PolygonCm polygon, string label = "New room")
    { RoomId = roomId; Polygon = polygon; Label = label; }
}

public sealed class SetRoomRoleCommand : EditorCommand
{
    public string RoomId { get; }
    public RoomRole Role { get; }
    public SetRoomRoleCommand(string roomId, RoomRole role) { RoomId = roomId; Role = role; }
}

public sealed class MoveRoomCommand : EditorCommand
{
    public string RoomId { get; }
    public int DeltaX { get; }
    public int DeltaY { get; }
    public MoveRoomCommand(string roomId, int deltaX, int deltaY)
    { RoomId = roomId; DeltaX = deltaX; DeltaY = deltaY; }
}

public sealed class ResizeRoomCommand : EditorCommand
{
    public string RoomId { get; }
    public PolygonCm Polygon { get; }
    public ResizeRoomCommand(string roomId, PolygonCm polygon) { RoomId = roomId; Polygon = polygon; }
}

public sealed class EditRoomVerticesCommand : EditorCommand
{
    public string RoomId { get; }
    public PolygonCm Polygon { get; }
    public EditRoomVerticesCommand(string roomId, PolygonCm polygon) { RoomId = roomId; Polygon = polygon; }
}

public sealed class DeleteRoomCommand : EditorCommand
{
    public string RoomId { get; }
    public string? ReplacementEntryRoomId { get; }
    public string? ReplacementExitRoomId { get; }

    public DeleteRoomCommand(string roomId, string? replacementEntryRoomId = null, string? replacementExitRoomId = null)
    { RoomId = roomId; ReplacementEntryRoomId = replacementEntryRoomId; ReplacementExitRoomId = replacementExitRoomId; }
}

public sealed class CreateConnectionCommand : EditorCommand
{
    public string RoomAId { get; }
    public string RoomBId { get; }
    public string ConnectionId { get; }
    public string CorridorId { get; }
    public string DoorAId { get; }
    public string DoorBId { get; }
    public bool PreferSpline { get; }

    public CreateConnectionCommand(string roomAId, string roomBId, bool preferSpline = false)
        : this(roomAId, roomBId, EditorIdentity.NewOpaqueId("connection"), EditorIdentity.NewOpaqueId("corridor"),
            EditorIdentity.NewOpaqueId("door"), EditorIdentity.NewOpaqueId("door"), preferSpline) { }

    public CreateConnectionCommand(string roomAId, string roomBId, string connectionId, string corridorId,
        string doorAId, string doorBId, bool preferSpline = false)
    {
        RoomAId = roomAId; RoomBId = roomBId; ConnectionId = connectionId; CorridorId = corridorId;
        DoorAId = doorAId; DoorBId = doorBId; PreferSpline = preferSpline;
    }
}

public sealed class DoorSegmentGeometry
{
    public string RoomId { get; }
    public PointCm A { get; }
    public PointCm B { get; }
    public DoorSegmentGeometry(string roomId, PointCm a, PointCm b) { RoomId = roomId; A = a; B = b; }
}

public sealed class EditConnectionGeometryCommand : EditorCommand
{
    public string ConnectionId { get; }
    public PolygonCm CorridorPolygon { get; }
    public IReadOnlyList<DoorSegmentGeometry> Doors { get; }
    public EditConnectionGeometryCommand(string connectionId, PolygonCm corridorPolygon, IEnumerable<DoorSegmentGeometry> doors)
    { ConnectionId = connectionId; CorridorPolygon = corridorPolygon; Doors = Array.AsReadOnly(doors.ToArray()); }
}

public sealed class MoveDoorCommand : EditorCommand
{
    public string ConnectionId { get; }
    public string DoorId { get; }
    public int DeltaX { get; }
    public int DeltaY { get; }
    public MoveDoorCommand(string connectionId, string doorId, int deltaX, int deltaY)
    { ConnectionId = connectionId; DoorId = doorId; DeltaX = deltaX; DeltaY = deltaY; }
}

/// <summary>Snaps one passage portal to a room wall and atomically reroutes its corridor.</summary>
public sealed class RelocatePortalCommand : EditorCommand
{
    public string ConnectionId { get; }
    public string DoorId { get; }
    public PointCm Target { get; }
    public RelocatePortalCommand(string connectionId, string doorId, PointCm target)
    { ConnectionId = connectionId; DoorId = doorId; Target = target; }
}

/// <summary>Sets the ordered interior control points of an orthogonal passage path.</summary>
public sealed class SetCorridorRouteCommand : EditorCommand
{
    public string ConnectionId { get; }
    public IReadOnlyList<PointCm> Bends { get; }
    public SetCorridorRouteCommand(string connectionId, IEnumerable<PointCm> bends)
    { ConnectionId = connectionId; Bends = Array.AsReadOnly(bends.ToArray()); }
}

/// <summary>Sets the authored cubic spline spans for one physical passage.</summary>
public sealed class SetSplineCorridorRouteCommand : EditorCommand
{
    public string ConnectionId { get; }
    public IReadOnlyList<CubicBezierSegment> Segments { get; }
    public SetSplineCorridorRouteCommand(string connectionId, IEnumerable<CubicBezierSegment> segments)
    {
        ConnectionId = connectionId;
        Segments = Array.AsReadOnly(segments.Take(DocumentLimits.MaxSplineSpans + 1).ToArray());
    }
}

/// <summary>Explicitly replaces a spline with a validated orthogonal route.</summary>
public sealed class ConvertSplineCorridorRouteCommand : EditorCommand
{
    public string ConnectionId { get; }
    public IReadOnlyList<PointCm> Bends { get; }
    public ConvertSplineCorridorRouteCommand(string connectionId, IEnumerable<PointCm> bends)
    { ConnectionId = connectionId; Bends = Array.AsReadOnly(bends.ToArray()); }
}

/// <summary>Moves one spline tangent control, optionally leaving its paired join tangent unchanged.</summary>
public sealed class MoveSplineControlPointCommand : EditorCommand
{
    public string ConnectionId { get; }
    public int SpanIndex { get; }
    public int ControlPointIndex { get; }
    public int DeltaX2 { get; }
    public int DeltaY2 { get; }
    public bool BreakTangent { get; }
    public MoveSplineControlPointCommand(string connectionId, int spanIndex, int controlPointIndex,
        int deltaX2, int deltaY2, bool breakTangent = false)
    {
        ConnectionId = connectionId;
        SpanIndex = spanIndex;
        ControlPointIndex = controlPointIndex;
        DeltaX2 = deltaX2;
        DeltaY2 = deltaY2;
        BreakTangent = breakTangent;
    }
}

/// <summary>Inserts a smooth spline anchor by subdividing one span at its midpoint.</summary>
public sealed class InsertSplineAnchorCommand : EditorCommand
{
    public string ConnectionId { get; }
    public int SpanIndex { get; }
    public InsertSplineAnchorCommand(string connectionId, int spanIndex)
    { ConnectionId = connectionId; SpanIndex = spanIndex; }
}

/// <summary>Moves an interior spline anchor and both adjacent tangent handles.</summary>
public sealed class MoveSplineAnchorCommand : EditorCommand
{
    public string ConnectionId { get; }
    public int AnchorIndex { get; }
    public int DeltaX2 { get; }
    public int DeltaY2 { get; }
    public MoveSplineAnchorCommand(string connectionId, int anchorIndex, int deltaX2, int deltaY2)
    { ConnectionId = connectionId; AnchorIndex = anchorIndex; DeltaX2 = deltaX2; DeltaY2 = deltaY2; }
}

/// <summary>Removes an interior spline anchor by locally refitting its two adjacent spans.</summary>
public sealed class DeleteSplineAnchorCommand : EditorCommand
{
    public string ConnectionId { get; }
    public int AnchorIndex { get; }
    public DeleteSplineAnchorCommand(string connectionId, int anchorIndex)
    { ConnectionId = connectionId; AnchorIndex = anchorIndex; }
}

/// <summary>Moves one existing interior path control point by a constrained map delta.</summary>
public sealed class MoveCorridorBendCommand : EditorCommand
{
    public string ConnectionId { get; }
    public int BendIndex { get; }
    public int DeltaX { get; }
    public int DeltaY { get; }
    public MoveCorridorBendCommand(string connectionId, int bendIndex, int deltaX, int deltaY)
    { ConnectionId = connectionId; BendIndex = bendIndex; DeltaX = deltaX; DeltaY = deltaY; }
}

/// <summary>Moves one interior orthogonal path segment perpendicular to its direction.</summary>
public sealed class MoveCorridorSegmentCommand : EditorCommand
{
    public string ConnectionId { get; }
    public int SegmentIndex { get; }
    public int DeltaX { get; }
    public int DeltaY { get; }
    public MoveCorridorSegmentCommand(string connectionId, int segmentIndex, int deltaX, int deltaY)
    { ConnectionId = connectionId; SegmentIndex = segmentIndex; DeltaX = deltaX; DeltaY = deltaY; }
}

public sealed class DeleteConnectionCommand : EditorCommand
{
    public string ConnectionId { get; }
    public DeleteConnectionCommand(string connectionId) => ConnectionId = connectionId;
}
