namespace Dungeon.Core;

internal static class AuthoringDocumentValidator
{
    private const string GeometryProfile = "simple-polygon-single-floor/v1";

    public static IReadOnlyList<Diagnostic> Validate(DungeonDocument document, bool allowDraftGenerationDigest)
        => Validate(document, allowDraftGenerationDigest, authoringDraft: false);

    public static IReadOnlyList<Diagnostic> ValidateDraftForAuthoring(DungeonDocument document)
    {
        if (document.SchemaVersion != 5 || document.DocumentState != DungeonDocumentState.Draft)
            return new[] { new Diagnostic("document.authoring-draft-required", "documentState",
                "Permissive authoring requires an explicit schema-5 Draft document.") };

        var errors = Validate(document, allowDraftGenerationDigest: false, authoringDraft: true)
            .Where(diagnostic => !IsPermissivePhysicalDiagnostic(diagnostic.Code)).ToList();
        foreach (var corridor in document.Corridors.Where(item => item.Route?.Mode == CorridorRouteMode.Spline))
        {
            var connection = document.Connections.SingleOrDefault(item => item.Id == corridor.ConnectionId);
            if (connection != null && !SplineRouteGeometry.TryValidateAuthoringStructure(document, connection,
                    corridor.Route.SplineSegments, out var error))
                errors.Add(new Diagnostic("route.spline-structure", $"corridors[{corridor.Id}].route", error));
        }
        return errors;
    }

    private static IReadOnlyList<Diagnostic> Validate(DungeonDocument document, bool allowDraftGenerationDigest,
        bool authoringDraft)
    {
        var errors = new List<Diagnostic>();
        void Add(string code, string path, string message) => errors.Add(new Diagnostic(code, path, message));

        if (document.Format != "dungeon.studio.project") Add("format.unsupported", "format", "Expected dungeon.studio.project.");
        if (document.SchemaVersion is not 2 and not 3 and not 4 and not 5) Add("version.unsupported", "schemaVersion", "Only schema versions 2, 3, 4, and 5 are supported by the authoring profile.");
        if (document.GeometryProfile != GeometryProfile) Add("geometry.unsupported", "geometryProfile", "Only simple-polygon-single-floor/v1 is supported by schema versions 2, 3, 4, and 5.");
        if (document.DocumentState is not DungeonDocumentState.Draft and not DungeonDocumentState.Validated)
            Add("document-state.invalid", "documentState", "Document state must be draft or validated.");

        ValidateString(document.ProjectId, "projectId", Add);
        ValidateString(document.Title, "title", Add);
        if (document.Origin == null)
        {
            Add("origin.missing", "origin", "Origin is required.");
            return errors;
        }
        ValidateHex(document.Origin.RequestDigest, "origin.requestDigest", Add);
        ValidateHex(document.Origin.PackLockFingerprint, "origin.packLockFingerprint", Add);
        ValidateString(document.Origin.GeneratorId, "origin.generatorId", Add);
        ValidateString(document.Origin.RulesRevision, "origin.rulesRevision", Add);
        ValidateString(document.Origin.DungeonTypeId, "origin.dungeonTypeId", Add);
        ValidateHex(document.Origin.GenerationResultDigest, "origin.generationResultDigest", Add, allowDraftGenerationDigest);

        var manualOrigin = string.Equals(document.Origin.GeneratorId, "studio.manual", StringComparison.Ordinal);
        var manualDraft = document.DocumentState == DungeonDocumentState.Draft && manualOrigin;
        if (document.PackLock.Count == 0 && !manualOrigin)
            Add("packlock.empty", "packLock", "At least one pack lock entry is required.");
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

        if (document.Floors.Count != 1) Add("floor.count", "floors", "Schema version 2 requires exactly one floor.");
        var floorIds = new HashSet<string>(StringComparer.Ordinal);
        var allIds = new HashSet<string>(StringComparer.Ordinal);
        void UniqueId(string id, string path)
        {
            ValidateString(id, path, Add);
            if (!allIds.Add(id)) Add("id.duplicate", path, "Identity is duplicated in the document.");
        }
        UniqueId(document.ProjectId, "projectId");
        foreach (var floor in document.Floors)
        {
            UniqueId(floor.Id, "floors[].id");
            floorIds.Add(floor.Id);
            if (floor.ElevationCm != 0) Add("floor.elevation", "floors[].elevationCm", "The single floor elevation must be zero.");
            ValidateString(floor.Label, "floors[].label", Add);
        }

        if ((document.Rooms.Count < 2 && !manualDraft) || document.Rooms.Count > DocumentLimits.MaxRooms)
            Add("rooms.count", "rooms", "Room count is outside the supported range.");
        if (document.Connections.Count > DocumentLimits.MaxConnections) Add("connections.count", "connections", "Connection limit exceeded.");
        if (document.Corridors.Count > DocumentLimits.MaxCorridors) Add("corridors.count", "corridors", "Corridor limit exceeded.");
        if (document.Doors.Count > DocumentLimits.MaxDoors) Add("doors.count", "doors", "Door limit exceeded.");

        var rooms = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
        foreach (var room in document.Rooms)
        {
            UniqueId(room.Id, "rooms[].id");
            if (!rooms.TryAdd(room.Id, room)) continue;
            if (room.Role is not RoomRole.Entrance and not RoomRole.Exit and not RoomRole.Room)
                Add("room.role-invalid", $"rooms[{room.Id}].role", "Room role is not supported.");
            if (!floorIds.Contains(room.FloorId)) Add("reference.floor", $"rooms[{room.Id}].floorId", "Room references an unknown floor.");
            ValidatePolygon(room.Polygon, $"rooms[{room.Id}].polygon", Add);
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
            if (PolygonGeometry.IsSimple(document.Rooms[i].Polygon) && PolygonGeometry.IsSimple(document.Rooms[j].Polygon)
                && PolygonGeometry.PolygonsTouchOrOverlap(document.Rooms[i].Polygon, document.Rooms[j].Polygon))
                Add("geometry.rooms-touch", "rooms", "Rooms may not overlap or touch, including at corners.");

        var entryRoles = document.Rooms.Where(room => room.Role == RoomRole.Entrance).ToArray();
        var exitRoles = document.Rooms.Where(room => room.Role == RoomRole.Exit).ToArray();
        var entryValid = manualDraft
            ? entryRoles.Length <= 1 && (entryRoles.Length == 0 ? document.EntryRoomId.Length == 0 : entryRoles[0].Id == document.EntryRoomId)
            : entryRoles.Length == 1 && entryRoles[0].Id == document.EntryRoomId;
        var exitValid = manualDraft
            ? exitRoles.Length <= 1 && (exitRoles.Length == 0 ? document.ExitRoomId.Length == 0 : exitRoles[0].Id == document.ExitRoomId)
            : exitRoles.Length == 1 && exitRoles[0].Id == document.ExitRoomId;
        if (!entryValid)
            Add("entry.invalid", "entryRoomId", "Entry must identify the unique entrance room.");
        if (!exitValid)
            Add("exit.invalid", "exitRoomId", "Exit must identify the unique exit room.");
        if (!string.IsNullOrEmpty(document.EntryRoomId) && document.EntryRoomId == document.ExitRoomId)
            Add("entry-exit.same", "exitRoomId", "Entry and exit must be distinct.");

        var connections = new Dictionary<string, ConnectionModel>(StringComparer.Ordinal);
        var logicalPairs = new Dictionary<(string Low, string High), int>();
        foreach (var connection in document.Connections)
        {
            UniqueId(connection.Id, "connections[].id");
            if (!connections.TryAdd(connection.Id, connection)) continue;
            if (string.CompareOrdinal(connection.FromRoomId, connection.ToRoomId) >= 0)
                Add("connection.order", $"connections[{connection.Id}]", "Undirected endpoint IDs must be in ordinal ascending order.");
            if (!rooms.ContainsKey(connection.FromRoomId) || !rooms.ContainsKey(connection.ToRoomId))
                Add("reference.room", $"connections[{connection.Id}]", "Connection references an unknown room.");
            if (connection.FromRoomId == connection.ToRoomId) Add("connection.self", $"connections[{connection.Id}]", "Self-connections are invalid.");
            var logicalPair = Pair(connection.FromRoomId, connection.ToRoomId);
            logicalPairs[logicalPair] = logicalPairs.GetValueOrDefault(logicalPair) + 1;
        }

        var corridors = new Dictionary<string, CorridorModel>(StringComparer.Ordinal);
        var corridorsByConnection = new Dictionary<string, CorridorModel>(StringComparer.Ordinal);
        foreach (var corridor in document.Corridors)
        {
            UniqueId(corridor.Id, "corridors[].id");
            if (!corridors.TryAdd(corridor.Id, corridor)) continue;
            if (!connections.ContainsKey(corridor.ConnectionId)) Add("reference.connection", $"corridors[{corridor.Id}].connectionId", "Corridor references an unknown connection.");
            else if (!corridorsByConnection.TryAdd(corridor.ConnectionId, corridor)) Add("corridor.duplicate", $"corridors[{corridor.Id}]", "A connection can have only one corridor.");
            if (!floorIds.Contains(corridor.FloorId)) Add("reference.floor", $"corridors[{corridor.Id}].floorId", "Corridor references an unknown floor.");
            ValidatePolygon(corridor.Polygon, $"corridors[{corridor.Id}].polygon", Add);
            if (document.SchemaVersion >= 3)
            {
                if (corridor.Route == null) Add("route.missing", $"corridors[{corridor.Id}].route", "Schema version 3 or later requires explicit automatic, manual, fixed, or spline route state.");
                else if (corridor.Route.Mode == CorridorRouteMode.Manual)
                {
                    if (corridor.Route.SplineSegments.Count != 0)
                        Add("route.manual-spline-controls", $"corridors[{corridor.Id}].route.segments", "Orthogonal routes cannot contain spline spans.");
                    if (!connections.TryGetValue(corridor.ConnectionId, out var routeConnection))
                        Add("route.connection-missing", $"corridors[{corridor.Id}].route", "Manual route does not reference a valid connection.");
                    else if (!CorridorRouteGeometry.TryMaterialize(document, routeConnection, corridor.Route.Bends, out var materialized, out var routeError))
                        Add("route.invalid", $"corridors[{corridor.Id}].route", routeError);
                    else
                    {
                        if (!materialized.Vertices.SequenceEqual(corridor.Polygon.Vertices))
                            Add("route.geometry-mismatch", $"corridors[{corridor.Id}].route", "Manual route bends must materialize to the stored corridor footprint exactly.");
                    }
                }
                else if (corridor.Route.Mode == CorridorRouteMode.Spline)
                {
                    if (document.SchemaVersion < 4)
                        Add("route.spline-schema", $"corridors[{corridor.Id}].route", "Spline routes require schema version 4.");
                    if (corridor.Route.Bends.Count != 0)
                        Add("route.spline-bends", $"corridors[{corridor.Id}].route.bends", "Spline routes cannot contain orthogonal bend points.");
                    if (!connections.TryGetValue(corridor.ConnectionId, out var splineConnection))
                        Add("route.connection-missing", $"corridors[{corridor.Id}].route", "Spline route does not reference a valid connection.");
                    else if (authoringDraft)
                    {
                        // Draft route structure is validated separately; physical materialization is advisory.
                    }
                    else if (!SplineRouteGeometry.TryMaterialize(document, splineConnection, corridor.Route.SplineSegments,
                        out var materialized, out var splineError))
                        Add("route.spline-invalid", $"corridors[{corridor.Id}].route", splineError);
                    else if (!materialized.Vertices.SequenceEqual(corridor.Polygon.Vertices))
                        Add("route.geometry-mismatch", $"corridors[{corridor.Id}].route", "Spline controls must materialize to the stored corridor footprint exactly.");
                }
                else if (corridor.Route.Mode == CorridorRouteMode.Fixed
                    && (corridor.Route.Bends.Count != 0 || corridor.Route.SplineSegments.Count != 0))
                    Add("route.fixed-controls", $"corridors[{corridor.Id}].route", "Fixed routes do not accept editable control points.");
                else if (corridor.Route.Mode == CorridorRouteMode.Automatic && corridor.Route.SplineSegments.Count != 0)
                    Add("route.automatic-spline-controls", $"corridors[{corridor.Id}].route.segments", "Automatic routes cannot contain spline spans.");
                else if (corridor.Route.Mode is not CorridorRouteMode.Automatic and not CorridorRouteMode.Manual and not CorridorRouteMode.Fixed and not CorridorRouteMode.Spline)
                    Add("route.mode", $"corridors[{corridor.Id}].route.mode", "Corridor route mode is unsupported.");
            }
        }

        var doorsByCorridor = new Dictionary<string, List<DoorModel>>(StringComparer.Ordinal);
        var doorByRoomCorridor = new Dictionary<(string RoomId, string CorridorId), DoorModel>();
        foreach (var door in document.Doors)
        {
            UniqueId(door.Id, "doors[].id");
            if (!PolygonGeometry.WithinBounds(door.A) || !PolygonGeometry.WithinBounds(door.B))
                Add("geometry.bounds", $"doors[{door.Id}]", "Door coordinate exceeds the 1,000,000 cm limit.");
            if (!rooms.ContainsKey(door.RoomId)) Add("reference.room", $"doors[{door.Id}].roomId", "Door references an unknown room.");
            if (!corridors.ContainsKey(door.CorridorId)) Add("reference.corridor", $"doors[{door.Id}].corridorId", "Door references an unknown corridor.");
            if (!floorIds.Contains(door.FloorId)) Add("reference.floor", $"doors[{door.Id}].floorId", "Door references an unknown floor.");
            if (door.A.CompareTo(door.B) >= 0) Add("door.order", $"doors[{door.Id}]", "Door endpoints must be in lexicographic ascending order.");
            if (!doorsByCorridor.TryGetValue(door.CorridorId, out var doors)) doorsByCorridor.Add(door.CorridorId, doors = new List<DoorModel>());
            doors.Add(door);
            if (!doorByRoomCorridor.TryAdd((door.RoomId, door.CorridorId), door)) Add("door.duplicate", $"doors[{door.Id}]", "Room and corridor can have only one door each.");
            ValidateString(door.DoorDefinitionId, $"doors[{door.Id}].doorDefinitionId", Add);
        }

        var physicalPairs = new Dictionary<(string Low, string High), int>();
        var physicalAdjacency = rooms.Keys.ToDictionary(id => id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var corridor in document.Corridors)
        {
            if (!doorsByCorridor.TryGetValue(corridor.Id, out var portalDoors) || portalDoors.Count != 2)
            {
                Add("door.count", $"corridors[{corridor.Id}]", "Each corridor requires exactly two endpoint doors.");
                continue;
            }

            var first = portalDoors[0];
            var second = portalDoors[1];
            if (first.RoomId == second.RoomId) Add("door.rooms", $"corridors[{corridor.Id}]", "Corridor doors must connect two distinct rooms.");
            foreach (var door in portalDoors)
            {
                if (!rooms.TryGetValue(door.RoomId, out var room)) continue;
                if (room.FloorId != corridor.FloorId || door.FloorId != corridor.FloorId)
                    Add("door.floor", $"doors[{door.Id}].floorId", "Door, room and corridor must share one floor.");
                if (!PolygonGeometry.DoorSegmentMatchesBoundaryPair(room.Polygon, corridor.Polygon, door.A, door.B))
                    Add("door.boundary", $"doors[{door.Id}]", "Door must be a 200 cm or wider strict subsegment shared by one room edge and one corridor edge.");
            }

            if (first.RoomId != second.RoomId)
            {
                var physicalPair = Pair(first.RoomId, second.RoomId);
                physicalPairs[physicalPair] = physicalPairs.GetValueOrDefault(physicalPair) + 1;
                if (physicalAdjacency.ContainsKey(first.RoomId) && physicalAdjacency.ContainsKey(second.RoomId))
                {
                    physicalAdjacency[first.RoomId].Add(second.RoomId);
                    physicalAdjacency[second.RoomId].Add(first.RoomId);
                }
            }

            if (connections.TryGetValue(corridor.ConnectionId, out var edge)
                && !Pair(edge.FromRoomId, edge.ToRoomId).Equals(Pair(first.RoomId, second.RoomId)))
                Add("physical.edge-mismatch", $"corridors[{corridor.Id}]", "Door endpoints do not realize the referenced logical edge.");

            foreach (var room in document.Rooms)
            {
                if (!PolygonGeometry.IsSimple(room.Polygon) || !PolygonGeometry.IsSimple(corridor.Polygon)) continue;
                if (!PolygonGeometry.PolygonsTouchOrOverlap(room.Polygon, corridor.Polygon)) continue;
                if (!doorByRoomCorridor.TryGetValue((room.Id, corridor.Id), out var door)
                    || !PolygonGeometry.DoorSegmentMatchesBoundaryPair(room.Polygon, corridor.Polygon, door.A, door.B)
                    || !PolygonGeometry.PolygonIntersectionsStayWithinSegment(room.Polygon, corridor.Polygon, door.A, door.B))
                    Add("geometry.false-contact", $"corridors[{corridor.Id}]", "Room and corridor may meet only along their associated door portal, without interior overlap.");
            }
        }

        for (var i = 0; i < document.Corridors.Count; i++)
        for (var j = i + 1; j < document.Corridors.Count; j++)
            if (PolygonGeometry.IsSimple(document.Corridors[i].Polygon) && PolygonGeometry.IsSimple(document.Corridors[j].Polygon)
                && PolygonGeometry.PolygonsTouchOrOverlap(document.Corridors[i].Polygon, document.Corridors[j].Polygon))
                Add("geometry.corridors-touch", "corridors", "Corridors may not overlap or touch.");

        foreach (var connection in document.Connections)
            if (!corridorsByConnection.ContainsKey(connection.Id)) Add("physical.corridor-missing", $"connections[{connection.Id}]", "Every logical edge requires exactly one corridor.");
        if (physicalPairs.Count != logicalPairs.Count
            || logicalPairs.Any(pair => !physicalPairs.TryGetValue(pair.Key, out var physicalCount) || physicalCount != pair.Value))
            Add("physical.graph-mismatch", "corridors", "Physical room adjacency must equal the logical graph.");

        if (rooms.ContainsKey(document.EntryRoomId))
        {
            var reached = Reach(document.EntryRoomId, physicalAdjacency);
            if (document.DocumentState == DungeonDocumentState.Validated)
            {
                if (reached.Count != rooms.Count) Add("physical.disconnected", "rooms", "A validated document requires every room to be physically reachable from the entrance.");
                if (!reached.Contains(document.ExitRoomId)) Add("physical.exit-unreachable", "exitRoomId", "Exit is not physically reachable from the entrance.");
            }
        }

        foreach (var room in document.Rooms)
            if (room.ParentRoomId != null && (!rooms.ContainsKey(room.ParentRoomId) || room.ParentRoomId == room.Id))
                Add("parent.invalid", $"rooms[{room.Id}].parentRoomId", "Parent reference is missing or self-referential.");
        ValidateParentCycles(document.Rooms, Add);
        return errors;
    }

    private static bool IsPermissivePhysicalDiagnostic(string code) => code is
        "door.boundary" or "geometry.rooms-touch" or "geometry.false-contact" or "geometry.corridors-touch"
        or "physical.edge-mismatch" or "physical.graph-mismatch" or "physical.disconnected"
        or "physical.exit-unreachable" or "route.spline-invalid" or "route.geometry-mismatch";

    private static void ValidatePolygon(PolygonCm polygon, string path, Action<string, string, string> add)
    {
        if (polygon == null || polygon.Vertices.Count < 3 || polygon.Vertices.Count > DocumentLimits.MaxVerticesPerRing)
        {
            add("geometry.vertices", path, "A simple polygon requires between 3 and 256 vertices.");
            return;
        }
        if (polygon.Vertices.Any(point => !PolygonGeometry.WithinBounds(point)))
            add("geometry.bounds", path, "Coordinate exceeds the 1,000,000 cm limit.");
        if (!PolygonGeometry.IsCanonical(polygon)) add("geometry.ring", path, "Polygon ring must be counter-clockwise, normalized, and start at its lexicographically least vertex.");
        if (!PolygonGeometry.IsSimple(polygon)) add("geometry.simple", path, "Polygon must be simple, non-degenerate, and have no self-intersections.");
    }

    private static void ValidateAppearance(MapAppearance? appearance, Action<string, string, string> add)
    {
        if (appearance == null) { add("appearance.missing", "appearance", "Appearance is required."); return; }
        ValidateString(appearance.StyleId, "appearance.styleId", add);
        foreach (var (value, path) in new[] { (appearance.Background, "background"), (appearance.RoomFill, "roomFill"),
                     (appearance.CorridorFill, "corridorFill"), (appearance.WallColor, "wallColor"),
                     (appearance.DoorColor, "doorColor"), (appearance.LabelColor, "labelColor"), (appearance.GridColor, "gridColor") })
            if (value == null || value.Length != 7 || value[0] != '#' || value.Substring(1).Any(character => !(character is >= '0' and <= '9' or >= 'a' and <= 'f')))
                add("appearance.color", "appearance." + path, "Color must be lowercase #rrggbb.");
    }

    private static void ValidateParentCycles(IReadOnlyList<RoomModel> rooms, Action<string, string, string> add)
    {
        var byId = new Dictionary<string, RoomModel>(StringComparer.Ordinal);
        foreach (var room in rooms) byId.TryAdd(room.Id, room);
        foreach (var room in rooms)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var current = room;
            while (current.ParentRoomId != null && byId.TryGetValue(current.ParentRoomId, out var parent))
            {
                if (!seen.Add(current.Id)) { add("parent.cycle", $"rooms[{room.Id}].parentRoomId", "Containment hierarchy must be acyclic."); break; }
                current = parent;
            }
        }
    }

    private static HashSet<string> Reach(string start, Dictionary<string, List<string>> adjacency)
    {
        var reached = new HashSet<string>(StringComparer.Ordinal) { start };
        var queue = new Queue<string>();
        queue.Enqueue(start);
        while (queue.Count > 0)
            foreach (var next in adjacency[queue.Dequeue()])
                if (reached.Add(next)) queue.Enqueue(next);
        return reached;
    }

    private static (string Low, string High) Pair(string left, string right) =>
        string.CompareOrdinal(left, right) <= 0 ? (left, right) : (right, left);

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
        if (value.Length != 64 || value.Any(character => !(character is >= '0' and <= '9' or >= 'a' and <= 'f')))
            add("digest.invalid", path, "Expected a lowercase SHA-256 digest.");
    }
}
