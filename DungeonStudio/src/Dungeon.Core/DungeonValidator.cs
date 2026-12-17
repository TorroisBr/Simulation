using System.Globalization;
using System.Text;

namespace Dungeon.Core;

public static class DungeonValidator
{
    private readonly struct Rect
    {
        public int MinX { get; } public int MinY { get; } public int MaxX { get; } public int MaxY { get; }
        public Rect(int minX, int minY, int maxX, int maxY) { MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY; }
    }

    private sealed class Portal
    {
        public DoorModel Door { get; }
        public int Side { get; }
        public Portal(DoorModel door, int side) { Door = door; Side = side; }
    }

    public static IReadOnlyList<Diagnostic> Validate(DungeonDocument document, bool allowDraftGenerationDigest = false)
    {
        if (document.SchemaVersion == 6)
            return ValidateContentDocument(document, allowDraftGenerationDigest, false);
        if (document.SchemaVersion is 2 or 3 or 4 or 5)
            return AuthoringDocumentValidator.Validate(document, allowDraftGenerationDigest);

        var errors = new List<Diagnostic>();
        void Add(string code, string path, string message) => errors.Add(new Diagnostic(code, path, message));
        if (document.Format != "dungeon.studio.project") Add("format.unsupported", "format", "Expected dungeon.studio.project.");
        if (document.SchemaVersion != 1) Add("version.unsupported", "schemaVersion", "Only schema version 1 is supported.");
        if (document.GeometryProfile != "rectangular-single-floor/v1") Add("geometry.unsupported", "geometryProfile", "Only rectangular-single-floor/v1 is supported.");
        ValidateString(document.ProjectId, "projectId", Add);
        ValidateString(document.Title, "title", Add);
        if (document.Origin == null) { Add("origin.missing", "origin", "Origin is required."); return errors; }
        ValidateHex(document.Origin.RequestDigest, "origin.requestDigest", Add);
        ValidateHex(document.Origin.PackLockFingerprint, "origin.packLockFingerprint", Add);
        ValidateString(document.Origin.GeneratorId, "origin.generatorId", Add);
        ValidateString(document.Origin.RulesRevision, "origin.rulesRevision", Add);
        ValidateString(document.Origin.DungeonTypeId, "origin.dungeonTypeId", Add);
        ValidateHex(document.Origin.GenerationResultDigest, "origin.generationResultDigest", Add, allowEmpty: allowDraftGenerationDigest);
        if (document.PackLock.Count == 0) Add("packlock.empty", "packLock", "At least one pack lock entry is required.");
        var packIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in document.PackLock)
        {
            if (!packIds.Add(entry.PackId)) Add("packlock.duplicate", "packLock", "Pack IDs must be unique.");
            ValidateString(entry.PackId, "packLock[].packId", Add);
            ValidateString(entry.Version, "packLock[].version", Add);
            ValidateHex(entry.Sha256, "packLock[].sha256", Add);
        }
        if (!string.Equals(DeterministicEncoding.ComputePackLockFingerprint(document.PackLock), document.Origin.PackLockFingerprint, StringComparison.Ordinal))
            Add("packlock.fingerprint", "origin.packLockFingerprint", "The lock fingerprint does not match the materialized pack lock.");
        ValidateAppearance(document.Appearance, Add);
        if (document.Floors.Count != 1) Add("floor.count", "floors", "Slice 1 requires exactly one floor.");
        if (document.Floors.Count == 1)
        {
            if (document.Floors[0].ElevationCm != 0) Add("floor.elevation", "floors[0].elevationCm", "Slice 1 floor elevation must be zero.");
            ValidateString(document.Floors[0].Id, "floors[0].id", Add);
            ValidateString(document.Floors[0].Label, "floors[0].label", Add);
        }
        if (document.Rooms.Count < 2 || document.Rooms.Count > DocumentLimits.MaxRooms) Add("rooms.count", "rooms", "Room count is outside the supported range.");
        if (document.Connections.Count > DocumentLimits.MaxConnections) Add("connections.count", "connections", "Connection limit exceeded.");
        if (document.Corridors.Count > DocumentLimits.MaxCorridors) Add("corridors.count", "corridors", "Corridor limit exceeded.");
        if (document.Doors.Count > DocumentLimits.MaxDoors) Add("doors.count", "doors", "Door limit exceeded.");

        var allIds = new HashSet<string>(StringComparer.Ordinal);
        void UniqueId(string id, string path)
        {
            ValidateString(id, path, Add);
            if (!allIds.Add(id)) Add("id.duplicate", path, "Identity is duplicated in the document.");
        }
        UniqueId(document.ProjectId, "projectId");
        foreach (var floor in document.Floors) UniqueId(floor.Id, "floors[].id");

        var floorIds = document.Floors.Select(f => f.Id).ToHashSet(StringComparer.Ordinal);
        var rooms = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
        var roomRects = new Dictionary<string, Rect>(StringComparer.Ordinal);
        foreach (var room in document.Rooms)
        {
            UniqueId(room.Id, "rooms[].id");
            if (!rooms.TryAdd(room.Id, room)) continue;
            if (!floorIds.Contains(room.FloorId)) Add("reference.floor", $"rooms[{room.Id}].floorId", "Room references an unknown floor.");
            if (!TryRect(room.Polygon, $"rooms[{room.Id}].polygon", Add, out var rect)) continue;
            roomRects.Add(room.Id, rect);
            if (room.ContentSnapshot == null) Add("content.missing", $"rooms[{room.Id}].contentSnapshot", "Room content snapshot is required.");
            else
            {
                ValidateString(room.ContentSnapshot.Label, $"rooms[{room.Id}].contentSnapshot.label", Add);
                if (room.ContentSnapshot.Tags.Count != room.ContentSnapshot.Tags.Distinct(StringComparer.Ordinal).Count())
                    Add("tags.duplicate", $"rooms[{room.Id}].contentSnapshot.tags", "Tags must be unique.");
                foreach (var tag in room.ContentSnapshot.Tags) ValidateString(tag, $"rooms[{room.Id}].contentSnapshot.tags", Add);
            }
            if (room.LabelOverride != null) ValidateString(room.LabelOverride, $"rooms[{room.Id}].labelOverride", Add);
            ValidateString(room.RoomDefinitionId, $"rooms[{room.Id}].roomDefinitionId", Add);
        }
        for (var i = 0; i < document.Rooms.Count; i++)
        for (var j = i + 1; j < document.Rooms.Count; j++)
            if (roomRects.TryGetValue(document.Rooms[i].Id, out var a) && roomRects.TryGetValue(document.Rooms[j].Id, out var b) && Touches(a, b))
                Add("geometry.rooms-touch", "rooms", "Rooms may not overlap or touch, including at corners.");

        var entryRoles = document.Rooms.Where(r => r.Role == RoomRole.Entrance).ToArray();
        var exitRoles = document.Rooms.Where(r => r.Role == RoomRole.Exit).ToArray();
        if (entryRoles.Length != 1 || entryRoles.FirstOrDefault()?.Id != document.EntryRoomId) Add("entry.invalid", "entryRoomId", "Entry must identify the unique entrance room.");
        if (exitRoles.Length != 1 || exitRoles.FirstOrDefault()?.Id != document.ExitRoomId) Add("exit.invalid", "exitRoomId", "Exit must identify the unique exit room.");
        if (document.EntryRoomId == document.ExitRoomId) Add("entry-exit.same", "exitRoomId", "Entry and exit must be distinct.");

        var connections = new Dictionary<string, ConnectionModel>(StringComparer.Ordinal);
        var logicalPairs = new Dictionary<(string Low, string High), int>();
        foreach (var connection in document.Connections)
        {
            UniqueId(connection.Id, "connections[].id");
            if (!connections.TryAdd(connection.Id, connection)) continue;
            if (string.CompareOrdinal(connection.FromRoomId, connection.ToRoomId) >= 0) Add("connection.order", $"connections[{connection.Id}]", "Undirected endpoint IDs must be in ordinal ascending order.");
            if (!rooms.ContainsKey(connection.FromRoomId) || !rooms.ContainsKey(connection.ToRoomId)) Add("reference.room", $"connections[{connection.Id}]", "Connection references an unknown room.");
            if (connection.FromRoomId == connection.ToRoomId) Add("connection.self", $"connections[{connection.Id}]", "Self-connections are invalid.");
            var logicalPair = Pair(connection.FromRoomId, connection.ToRoomId);
            logicalPairs[logicalPair] = logicalPairs.GetValueOrDefault(logicalPair) + 1;
        }

        var corridors = new Dictionary<string, CorridorModel>(StringComparer.Ordinal);
        var corridorsByConnection = new Dictionary<string, CorridorModel>(StringComparer.Ordinal);
        var corridorRects = new Dictionary<string, Rect>(StringComparer.Ordinal);
        foreach (var corridor in document.Corridors)
        {
            UniqueId(corridor.Id, "corridors[].id");
            if (!corridors.TryAdd(corridor.Id, corridor)) continue;
            if (!connections.ContainsKey(corridor.ConnectionId)) Add("reference.connection", $"corridors[{corridor.Id}].connectionId", "Corridor references an unknown connection.");
            else if (!corridorsByConnection.TryAdd(corridor.ConnectionId, corridor)) Add("corridor.duplicate", $"corridors[{corridor.Id}]", "An edge can have only one corridor.");
            if (!floorIds.Contains(corridor.FloorId)) Add("reference.floor", $"corridors[{corridor.Id}].floorId", "Corridor references an unknown floor.");
            if (TryRect(corridor.Polygon, $"corridors[{corridor.Id}].polygon", Add, out var rect)) corridorRects.Add(corridor.Id, rect);
        }
        foreach (var pair in corridorsByConnection)
            if (connections.TryGetValue(pair.Key, out var connection) && pair.Value.FloorId != rooms.GetValueOrDefault(connection.FromRoomId)?.FloorId)
                Add("corridor.floor", $"corridors[{pair.Value.Id}].floorId", "Corridor and endpoint rooms must share the same floor.");

        var doorsByCorridor = new Dictionary<string, List<DoorModel>>(StringComparer.Ordinal);
        var doorsByRoomCorridor = new HashSet<(string RoomId, string CorridorId)>();
        foreach (var door in document.Doors)
        {
            UniqueId(door.Id, "doors[].id");
            if (!PointWithin(door.A) || !PointWithin(door.B))
            { Add("geometry.bounds", $"doors[{door.Id}]", "Door coordinate exceeds the 1,000,000 cm limit."); continue; }
            if (!rooms.ContainsKey(door.RoomId)) Add("reference.room", $"doors[{door.Id}].roomId", "Door references an unknown room.");
            if (!corridors.ContainsKey(door.CorridorId)) Add("reference.corridor", $"doors[{door.Id}].corridorId", "Door references an unknown corridor.");
            if (!floorIds.Contains(door.FloorId)) Add("reference.floor", $"doors[{door.Id}].floorId", "Door references an unknown floor.");
            if (door.A.CompareTo(door.B) >= 0) Add("door.order", $"doors[{door.Id}]", "Door endpoints must be in lexicographic ascending order.");
            if (door.A.X != door.B.X && door.A.Y != door.B.Y) Add("door.diagonal", $"doors[{door.Id}]", "Door segment must be axis aligned.");
            if (!doorsByCorridor.TryGetValue(door.CorridorId, out var list)) doorsByCorridor.Add(door.CorridorId, list = new List<DoorModel>());
            list.Add(door);
            if (!doorsByRoomCorridor.Add((door.RoomId, door.CorridorId))) Add("door.duplicate", $"doors[{door.Id}]", "Room and corridor can have only one door each.");
            ValidateString(door.DoorDefinitionId, $"doors[{door.Id}].doorDefinitionId", Add);
        }

        var physicalPairs = new Dictionary<(string Low, string High), int>();
        var physicalAdjacency = rooms.Keys.ToDictionary(id => id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var corridor in document.Corridors)
        {
            if (!corridorRects.TryGetValue(corridor.Id, out var corridorRect)) continue;
            if (!doorsByCorridor.TryGetValue(corridor.Id, out var portalDoors) || portalDoors.Count != 2)
            { Add("door.count", $"corridors[{corridor.Id}]", "Each corridor requires exactly two endpoint doors."); continue; }
            var portals = new List<Portal>();
            foreach (var door in portalDoors)
            {
                if (!roomRects.TryGetValue(door.RoomId, out var roomRect)) continue;
                var roomSide = SideForSegment(roomRect, door.A, door.B);
                var corridorSide = CorridorEndSide(corridorRect, door.A, door.B);
                if (roomSide < 0) Add("door.room-contact", $"doors[{door.Id}]", "Door must lie strictly inside one wall of its room.");
                if (corridorSide < 0 || !IsCorridorEnd(corridorRect, door.A, door.B, corridorSide))
                    Add("door.corridor-contact", $"doors[{door.Id}]", "Door must occupy one complete corridor end.");
                if (Distance(door.A, door.B) < DocumentLimits.MinimumPassageWidthCm)
                    Add("door.width", $"doors[{door.Id}]", "Door width is below the 200 cm minimum.");
                if (roomSide >= 0 && corridorSide >= 0) portals.Add(new Portal(door, corridorSide));
            }
            if (portals.Count == 2)
            {
                var opposite = (portals[0].Side == 0 && portals[1].Side == 1) || (portals[0].Side == 1 && portals[1].Side == 0)
                    || (portals[0].Side == 2 && portals[1].Side == 3) || (portals[0].Side == 3 && portals[1].Side == 2);
                if (!opposite) Add("door.opposite-ends", $"corridors[{corridor.Id}]", "Corridor doors must lie on opposite ends.");
                var roomA = portals[0].Door.RoomId; var roomB = portals[1].Door.RoomId;
                var physicalPair = Pair(roomA, roomB);
                physicalPairs[physicalPair] = physicalPairs.GetValueOrDefault(physicalPair) + 1;
                if (physicalAdjacency.ContainsKey(roomA) && physicalAdjacency.ContainsKey(roomB))
                { physicalAdjacency[roomA].Add(roomB); physicalAdjacency[roomB].Add(roomA); }
                if (connections.TryGetValue(corridor.ConnectionId, out var edge)
                    && !Pair(edge.FromRoomId, edge.ToRoomId).Equals(Pair(roomA, roomB)))
                    Add("physical.edge-mismatch", $"corridors[{corridor.Id}]", "Door endpoints do not realize the referenced logical edge.");
            }

            foreach (var room in document.Rooms)
            {
                if (!roomRects.TryGetValue(room.Id, out var roomRect)) continue;
                if (AreaOverlaps(roomRect, corridorRect)) Add("geometry.corridor-overlap", $"corridors[{corridor.Id}]", "Corridor interior overlaps a room.");
                if (!Touches(roomRect, corridorRect)) continue;
                var hasDoor = portalDoors.Any(door => door.RoomId == room.Id && SegmentMatchesDoorContact(roomRect, corridorRect, door.A, door.B));
                if (!hasDoor) Add("geometry.false-contact", $"corridors[{corridor.Id}]", "Room/corridor contact must be exactly a validated door portal.");
            }
        }

        for (var i = 0; i < document.Corridors.Count; i++)
        for (var j = i + 1; j < document.Corridors.Count; j++)
            if (corridorRects.TryGetValue(document.Corridors[i].Id, out var a) && corridorRects.TryGetValue(document.Corridors[j].Id, out var b) && Touches(a, b))
                Add("geometry.corridors-touch", "corridors", "Corridors may not overlap or touch.");

        foreach (var connection in document.Connections)
            if (!corridorsByConnection.ContainsKey(connection.Id)) Add("physical.corridor-missing", $"connections[{connection.Id}]", "Every logical edge requires exactly one corridor.");
        if (physicalPairs.Count != logicalPairs.Count
            || logicalPairs.Any(pair => !physicalPairs.TryGetValue(pair.Key, out var physicalCount) || physicalCount != pair.Value))
            Add("physical.graph-mismatch", "corridors", "Physical room adjacency must equal the logical graph.");
        if (rooms.ContainsKey(document.EntryRoomId))
        {
            var reached = Reach(document.EntryRoomId, physicalAdjacency);
            if (reached.Count != rooms.Count) Add("physical.disconnected", "rooms", "Every room must be physically reachable from the entrance.");
            if (!reached.Contains(document.ExitRoomId)) Add("physical.exit-unreachable", "exitRoomId", "Exit is not physically reachable from the entrance.");
        }
        foreach (var room in document.Rooms)
            if (room.ParentRoomId != null && (!rooms.ContainsKey(room.ParentRoomId) || room.ParentRoomId == room.Id))
                Add("parent.invalid", $"rooms[{room.Id}].parentRoomId", "Parent reference is missing or self-referential.");
        ValidateParentCycles(document.Rooms, Add);
        return errors;
    }

    /// <summary>Checks the strict physical contract and requires explicit simulation-ready state.</summary>
    public static IReadOnlyList<Diagnostic> ValidateForSimulation(DungeonDocument document)
    {
        var errors = Validate(document).ToList();
        if (document.SchemaVersion == 6)
            errors.Add(new Diagnostic("version.consumer-unsupported", "schemaVersion", "Schema 6 requires explicit consumer support."));
        if (document.DocumentState != DungeonDocumentState.Validated
            && !errors.Any(error => error.Code == "document.not-validated"))
            errors.Add(new Diagnostic("document.not-validated", "documentState",
                "Draft documents are not simulation-ready. Validate and promote the document first."));
        return errors;
    }

    /// <summary>Authoring entry point: only explicit schema-5 Draft documents may bypass physical checks.</summary>
    public static IReadOnlyList<Diagnostic> ValidateForAuthoring(DungeonDocument document) =>
        document.SchemaVersion == 6 ? ValidateContentDocument(document, false, true) :
        document.SchemaVersion == 5 && document.DocumentState == DungeonDocumentState.Draft
            ? AuthoringDocumentValidator.ValidateDraftForAuthoring(document)
            : Validate(document);

    private static IReadOnlyList<Diagnostic> ValidateContentDocument(DungeonDocument document, bool allowDigest, bool authoring)
    {
        var legacy = new DungeonDocument(document.ProjectId, document.Title, document.Origin, document.PackLock,
            document.Appearance, document.Floors, document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, document.Doors, document.Format,
            document.GeometryProfile == "rectangular-single-floor/v1" ? 1 : 5, document.GeometryProfile, document.DocumentState);
        var errors = (authoring && legacy.SchemaVersion == 5 && legacy.DocumentState == DungeonDocumentState.Draft
            ? AuthoringDocumentValidator.ValidateDraftForAuthoring(legacy) : Validate(legacy, allowDigest)).ToList();
        // Rectangular legacy validation does not inspect route controls. Check the schema-5
        // route contract as well without changing the stored geometry profile or classification.
        if (document.GeometryProfile == "rectangular-single-floor/v1")
        {
            var routeProjection = new DungeonDocument(document.ProjectId, document.Title, document.Origin,
                document.PackLock, document.Appearance, document.Floors, document.Rooms, document.EntryRoomId,
                document.ExitRoomId, document.Connections, document.Corridors, document.Doors, document.Format,
                5, "simple-polygon-single-floor/v1", document.DocumentState);
            var routeErrors = authoring && document.DocumentState == DungeonDocumentState.Draft
                ? AuthoringDocumentValidator.ValidateDraftForAuthoring(routeProjection)
                : AuthoringDocumentValidator.Validate(routeProjection, allowDigest);
            errors.AddRange(routeErrors.Where(x => x.Code.StartsWith("route.", StringComparison.Ordinal)));
        }
        void Add(string code, string path, string message) => errors.Add(new Diagnostic(code, path, message));
        var rooms = document.Rooms.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        var ids = document.Floors.Select(x => x.Id).Concat(rooms).Concat(document.Connections.Select(x => x.Id))
            .Concat(document.Corridors.Select(x => x.Id)).Concat(document.Doors.Select(x => x.Id))
            .Append(document.ProjectId).ToHashSet(StringComparer.Ordinal);
        bool Text(string? value, int limit) => value != null && value.Length <= limit &&
            IsValidUnicode(value);
        static bool IsValidUnicode(string value)
        {
            for (var i = 0; i < value.Length; i++)
            {
                if (char.IsHighSurrogate(value[i]))
                {
                    if (++i >= value.Length || !char.IsLowSurrogate(value[i])) return false;
                }
                else if (char.IsLowSurrogate(value[i])) return false;
            }
            return true;
        }
        var textRooms = new HashSet<string>(StringComparer.Ordinal);
        foreach (var text in document.RoomTexts)
            if (!rooms.Contains(text.RoomId) || !textRooms.Add(text.RoomId) || !Text(text.Description, 4096) || !Text(text.Purpose, 256))
                Add("content.room-text", text.RoomId, "Invalid or duplicate room text.");
        if (document.AuthoredContents.Count > 4096) Add("content.count", "authoredContents", "Too many authored items.");
        var containers = document.AuthoredContents.Where(x => x.Kind == AuthoredContentKind.Container)
            .Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var item in document.AuthoredContents)
        {
            if (string.IsNullOrWhiteSpace(item.Id) || !ids.Add(item.Id) || !Text(item.Id, 256)
                || string.IsNullOrWhiteSpace(item.Name) || !Text(item.Name, 256) || !Text(item.Description, 4096))
                Add("content.item", item.Id, "Invalid or duplicate authored item.");
            if (item.Kind == AuthoredContentKind.Container
                ? item.Owner.Kind != ContentOwnerKind.Room || !rooms.Contains(item.Owner.Id) || item.Reference != null
                : item.Kind != AuthoredContentKind.Object ||
                  !(item.Owner.Kind == ContentOwnerKind.Room && rooms.Contains(item.Owner.Id)
                    || item.Owner.Kind == ContentOwnerKind.Container && containers.Contains(item.Owner.Id)))
                Add("content.owner", item.Id, "Invalid content owner or reference.");
            if (item.Reference != null && (!Enum.IsDefined(typeof(ContentReferenceKind), item.Reference.Kind)
                || string.IsNullOrWhiteSpace(item.Reference.Id) || !Text(item.Reference.Id, 256)))
                Add("content.reference", item.Id, "Invalid typed reference.");
        }
        var doors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var mechanism in document.DoorMechanisms)
            if (string.IsNullOrWhiteSpace(mechanism.Id) || !ids.Add(mechanism.Id) || !Text(mechanism.Id, 256)
                || string.IsNullOrWhiteSpace(mechanism.DoorId) || !Text(mechanism.DoorId, 256) || !doors.Add(mechanism.DoorId)
                || string.IsNullOrWhiteSpace(mechanism.Name) || !Text(mechanism.Name, 256) || !Text(mechanism.Description, 4096))
                Add("content.mechanism", mechanism.Id, "Invalid or duplicate mechanism.");
        return errors;
    }

    private static bool TryRect(PolygonCm polygon, string path, Action<string, string, string> add, out Rect rect)
    {
        rect = default;
        if (polygon == null || polygon.Vertices.Count != 4) { add("geometry.rectangle", path, "Slice 1 requires four rectangle vertices."); return false; }
        var points = polygon.Vertices;
        if (points.Distinct().Count() != 4) { add("geometry.duplicate-vertex", path, "Polygon vertices must be unique."); return false; }
        var minX = points.Min(p => p.X); var minY = points.Min(p => p.Y); var maxX = points.Max(p => p.X); var maxY = points.Max(p => p.Y);
        if (minX >= maxX || minY >= maxY) { add("geometry.area", path, "Rectangle must have positive area."); return false; }
        if (new[] { minX, minY, maxX, maxY }.Any(value => Math.Abs((long)value) > DocumentLimits.MaxCoordinateCm))
        { add("geometry.bounds", path, "Coordinate exceeds the 1,000,000 cm limit."); return false; }
        var expected = new[] { new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY) };
        if (!points.SequenceEqual(expected)) add("geometry.ring", path, "Rectangle ring must be counter-clockwise from its lexicographically least vertex.");
        rect = new Rect(minX, minY, maxX, maxY); return true;
    }

    private static bool Touches(Rect a, Rect b) => a.MinX <= b.MaxX && b.MinX <= a.MaxX && a.MinY <= b.MaxY && b.MinY <= a.MaxY;
    private static bool AreaOverlaps(Rect a, Rect b) => Math.Max(a.MinX, b.MinX) < Math.Min(a.MaxX, b.MaxX) && Math.Max(a.MinY, b.MinY) < Math.Min(a.MaxY, b.MaxY);
    private static int Distance(PointCm a, PointCm b) => checked(Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y));
    private static (string Low, string High) Pair(string a, string b) =>
        string.CompareOrdinal(a, b) <= 0 ? (a, b) : (b, a);

    // Side tokens: 0=min-X, 1=max-X, 2=min-Y, 3=max-Y.
    private static int SideForSegment(Rect rect, PointCm a, PointCm b)
    {
        if (a.X == b.X && a.X == rect.MinX && Math.Min(a.Y, b.Y) > rect.MinY && Math.Max(a.Y, b.Y) < rect.MaxY) return 0;
        if (a.X == b.X && a.X == rect.MaxX && Math.Min(a.Y, b.Y) > rect.MinY && Math.Max(a.Y, b.Y) < rect.MaxY) return 1;
        if (a.Y == b.Y && a.Y == rect.MinY && Math.Min(a.X, b.X) > rect.MinX && Math.Max(a.X, b.X) < rect.MaxX) return 2;
        if (a.Y == b.Y && a.Y == rect.MaxY && Math.Min(a.X, b.X) > rect.MinX && Math.Max(a.X, b.X) < rect.MaxX) return 3;
        return -1;
    }

    private static int CorridorEndSide(Rect rect, PointCm a, PointCm b)
    {
        if (a.X == b.X && (a.X == rect.MinX || a.X == rect.MaxX)
            && Math.Min(a.Y, b.Y) == rect.MinY && Math.Max(a.Y, b.Y) == rect.MaxY
            && rect.MaxY - rect.MinY <= rect.MaxX - rect.MinX) return a.X == rect.MinX ? 0 : 1;
        if (a.Y == b.Y && (a.Y == rect.MinY || a.Y == rect.MaxY)
            && Math.Min(a.X, b.X) == rect.MinX && Math.Max(a.X, b.X) == rect.MaxX
            && rect.MaxX - rect.MinX <= rect.MaxY - rect.MinY) return a.Y == rect.MinY ? 2 : 3;
        return -1;
    }

    private static bool PointWithin(PointCm point) =>
        Math.Abs((long)point.X) <= DocumentLimits.MaxCoordinateCm && Math.Abs((long)point.Y) <= DocumentLimits.MaxCoordinateCm;

    private static bool IsCorridorEnd(Rect rect, PointCm a, PointCm b, int side)
    {
        var length = Distance(a, b);
        return side switch
        {
            0 or 1 => a.X == b.X && Math.Min(a.Y, b.Y) == rect.MinY && Math.Max(a.Y, b.Y) == rect.MaxY
                      && rect.MaxY - rect.MinY <= rect.MaxX - rect.MinX && length == rect.MaxY - rect.MinY,
            2 or 3 => a.Y == b.Y && Math.Min(a.X, b.X) == rect.MinX && Math.Max(a.X, b.X) == rect.MaxX
                      && rect.MaxX - rect.MinX <= rect.MaxY - rect.MinY && length == rect.MaxX - rect.MinX,
            _ => false
        };
    }

    private static bool SegmentMatchesDoorContact(Rect room, Rect corridor, PointCm a, PointCm b)
    {
        var length = Distance(a, b);
        return length >= DocumentLimits.MinimumPassageWidthCm
            && ((a.X == b.X && (a.X == room.MinX || a.X == room.MaxX) && (a.X == corridor.MinX || a.X == corridor.MaxX)
                 && Math.Min(a.Y, b.Y) == Math.Max(room.MinY, corridor.MinY) && Math.Max(a.Y, b.Y) == Math.Min(room.MaxY, corridor.MaxY))
                || (a.Y == b.Y && (a.Y == room.MinY || a.Y == room.MaxY) && (a.Y == corridor.MinY || a.Y == corridor.MaxY)
                    && Math.Min(a.X, b.X) == Math.Max(room.MinX, corridor.MinX) && Math.Max(a.X, b.X) == Math.Min(room.MaxX, corridor.MaxX)));
    }

    private static HashSet<string> Reach(string start, Dictionary<string, List<string>> adjacency)
    {
        var reached = new HashSet<string>(StringComparer.Ordinal) { start }; var queue = new Queue<string>(); queue.Enqueue(start);
        while (queue.Count > 0) foreach (var next in adjacency[queue.Dequeue()]) if (reached.Add(next)) queue.Enqueue(next);
        return reached;
    }

    private static void ValidateParentCycles(IReadOnlyList<RoomModel> rooms, Action<string, string, string> add)
    {
        var byId = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
        foreach (var room in rooms)
            if (room.Id != null) byId.TryAdd(room.Id, room);
        foreach (var room in rooms)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal); var current = room;
            while (current.ParentRoomId != null && byId.TryGetValue(current.ParentRoomId, out var parent))
            {
                if (!seen.Add(current.Id)) { add("parent.cycle", $"rooms[{room.Id}].parentRoomId", "Containment hierarchy must be acyclic."); break; }
                current = parent;
            }
        }
    }

    private static void ValidateAppearance(MapAppearance? appearance, Action<string, string, string> add)
    {
        if (appearance == null) { add("appearance.missing", "appearance", "Appearance is required."); return; }
        ValidateString(appearance.StyleId, "appearance.styleId", add);
        foreach (var (value, path) in new[] { (appearance.Background, "background"), (appearance.RoomFill, "roomFill"),
                     (appearance.CorridorFill, "corridorFill"), (appearance.WallColor, "wallColor"),
                     (appearance.DoorColor, "doorColor"), (appearance.LabelColor, "labelColor"), (appearance.GridColor, "gridColor") })
            if (value.Length != 7 || value[0] != '#' || value.Substring(1).Any(c => !(c is >= '0' and <= '9' or >= 'a' and <= 'f')))
                add("appearance.color", "appearance." + path, "Color must be lowercase #rrggbb.");
    }

    private static void ValidateString(string? value, string path, Action<string, string, string> add)
    {
        if (value == null) { add("string.null", path, "String value is required."); return; }
        if (value.Length > DocumentLimits.MaxStringCodeUnits) add("string.length", path, "String exceeds 256 UTF-16 code units.");
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsHighSurrogate(value[i])) { if (i + 1 < value.Length && char.IsLowSurrogate(value[i + 1])) i++; else add("string.scalar", path, "Unpaired UTF-16 surrogate is invalid."); }
            else if (char.IsLowSurrogate(value[i])) add("string.scalar", path, "Unpaired UTF-16 surrogate is invalid.");
        }
    }

    private static void ValidateHex(string value, string path, Action<string, string, string> add, bool allowEmpty = false)
    {
        if (allowEmpty && value.Length == 0) return;
        if (value.Length != 64 || value.Any(c => !(c is >= '0' and <= '9' or >= 'a' and <= 'f')))
            add("digest.invalid", path, "Expected a lowercase SHA-256 digest.");
    }
}
