using System.Globalization;
using System.Security.Cryptography;
using Dungeon.Core;

namespace WorldAtlas.Desktop.Dungeon;

public enum DungeonElementKind
{
    Room,
    Passage
}

public sealed record DungeonElementKey(string SnapshotKey, DungeonElementKind Kind, string ElementId);

public sealed record DungeonSelectionItem(DungeonElementKey Key, string Label, string Detail);

public sealed record DungeonInspectorFact(string Name, string DisplayValue);

public readonly record struct DungeonViewportBounds(double MinX, double MinY, double MaxX, double MaxY)
{
    public double Width => MaxX - MinX;
    public double Height => MaxY - MinY;
    public double CenterX => MinX + Width / 2d;
    public double CenterY => MinY + Height / 2d;
}

public sealed class DungeonViewerSnapshot
{
    private readonly Dictionary<string, RoomModel> _roomsById;
    private readonly Dictionary<string, ConnectionModel> _connectionsById;
    private readonly Dictionary<string, CorridorModel> _corridorsByConnectionId;
    private readonly Dictionary<string, FloorModel> _floorsById;

    public DungeonDocument Document { get; }
    public MapScene Scene { get; }
    public string CanonicalDigest { get; }
    public string RawFileDigest { get; }
    public DungeonViewportBounds VisibleBounds { get; }
    public IReadOnlyList<DungeonSelectionItem> SelectionItems { get; }

    internal DungeonViewerSnapshot(
        DungeonDocument document,
        MapScene scene,
        string canonicalDigest,
        string rawFileDigest,
        DungeonViewportBounds visibleBounds)
    {
        Document = document;
        Scene = scene;
        CanonicalDigest = canonicalDigest;
        RawFileDigest = rawFileDigest;
        VisibleBounds = visibleBounds;
        _roomsById = document.Rooms.ToDictionary(room => room.Id, StringComparer.Ordinal);
        _connectionsById = document.Connections.ToDictionary(connection => connection.Id, StringComparer.Ordinal);
        _corridorsByConnectionId = document.Corridors.ToDictionary(corridor => corridor.ConnectionId, StringComparer.Ordinal);
        _floorsById = document.Floors.ToDictionary(floor => floor.Id, StringComparer.Ordinal);
        SelectionItems = BuildSelectionItems();
    }

    public string ProjectTitle => string.IsNullOrWhiteSpace(Document.Title) ? "Dungeon project" : Document.Title;

    public string FloorSummary
    {
        get
        {
            var floor = Document.Floors[0];
            return $"{floor.Label} · {floor.Id} · elevation {floor.ElevationCm.ToString(CultureInfo.InvariantCulture)} cm";
        }
    }

    public string OriginSummary =>
        $"{Document.Origin.GeneratorId} v{Document.Origin.GeneratorVersion} · seed {Document.Origin.Seed.ToString(CultureInfo.InvariantCulture)}";

    public IReadOnlyList<DungeonInspectorFact> BuildInspectorFacts(DungeonElementKey? key)
    {
        if (key is null || !StringComparer.Ordinal.Equals(key.SnapshotKey, CanonicalDigest))
        {
            return [new DungeonInspectorFact("Selection", "Select a room or passage from the drawing or list.")];
        }

        if (key.Kind == DungeonElementKind.Room && _roomsById.TryGetValue(key.ElementId, out var room))
        {
            var role = StringComparer.Ordinal.Equals(room.Id, Document.EntryRoomId)
                ? "Entry"
                : StringComparer.Ordinal.Equals(room.Id, Document.ExitRoomId)
                    ? "Exit"
                    : "Room";
            var floor = _floorsById[room.FloorId];
            return
            [
                new DungeonInspectorFact("Room ID", room.Id),
                new DungeonInspectorFact("Effective label", room.DisplayLabel),
                new DungeonInspectorFact("Role", role),
                new DungeonInspectorFact("Floor", $"{floor.Label} · {floor.Id}"),
                new DungeonInspectorFact("Room definition", room.RoomDefinitionId),
                new DungeonInspectorFact("Polygon vertices", room.Polygon.Vertices.Count.ToString(CultureInfo.InvariantCulture))
            ];
        }

        if (key.Kind == DungeonElementKind.Passage && _connectionsById.TryGetValue(key.ElementId, out var connection)
            && _corridorsByConnectionId.TryGetValue(key.ElementId, out var corridor))
        {
            var fromRoom = _roomsById[connection.FromRoomId];
            var toRoom = _roomsById[connection.ToRoomId];
            var facts = new List<DungeonInspectorFact>
            {
                new("Connection ID", connection.Id),
                new("Corridor ID", corridor.Id),
                new("From room", $"{fromRoom.DisplayLabel} · {fromRoom.Id}"),
                new("To room", $"{toRoom.DisplayLabel} · {toRoom.Id}"),
                new("Floor", _floorsById[corridor.FloorId].Label),
                new("Route mode", corridor.Route.Mode.ToString())
            };
            var doors = Document.Doors
                .Where(door => StringComparer.Ordinal.Equals(door.CorridorId, corridor.Id))
                .OrderBy(door => door.Id, StringComparer.Ordinal);
            foreach (var door in doors)
            {
                facts.Add(new DungeonInspectorFact(
                    $"Door segment · {door.Id}",
                    $"{PointText(door.A)} → {PointText(door.B)} · room {door.RoomId}"));
            }

            return facts;
        }

        return [new DungeonInspectorFact("Selection", "The selected element is not part of this displayed document revision.")];
    }

    private IReadOnlyList<DungeonSelectionItem> BuildSelectionItems()
    {
        var items = new List<DungeonSelectionItem>(Document.Rooms.Count + Document.Connections.Count);
        foreach (var room in Document.Rooms.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var role = StringComparer.Ordinal.Equals(room.Id, Document.EntryRoomId)
                ? "Entry"
                : StringComparer.Ordinal.Equals(room.Id, Document.ExitRoomId)
                    ? "Exit"
                    : "Room";
            items.Add(new DungeonSelectionItem(
                new DungeonElementKey(CanonicalDigest, DungeonElementKind.Room, room.Id),
                $"{role} · {room.DisplayLabel}",
                $"Room ID {room.Id}"));
        }

        foreach (var connection in Document.Connections.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var fromRoom = _roomsById[connection.FromRoomId];
            var toRoom = _roomsById[connection.ToRoomId];
            var corridor = _corridorsByConnectionId[connection.Id];
            items.Add(new DungeonSelectionItem(
                new DungeonElementKey(CanonicalDigest, DungeonElementKind.Passage, connection.Id),
                $"Passage · {fromRoom.DisplayLabel} ↔ {toRoom.DisplayLabel} · {connection.Id[..Math.Min(8, connection.Id.Length)]}",
                $"Connection {connection.Id} · Corridor {corridor.Id}"));
        }

        return items.AsReadOnly();
    }

    private static string PointText(PointCm point) =>
        $"({point.X.ToString(CultureInfo.InvariantCulture)}, {point.Y.ToString(CultureInfo.InvariantCulture)}) cm";
}
