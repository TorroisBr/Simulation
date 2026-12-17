namespace Dungeon.Core;

internal static class EditorCommandApplier
{
    private const string SimplePolygonProfile = "simple-polygon-single-floor/v1";
    private const string RectangleProfile = "rectangular-single-floor/v1";
    private const int MaxRouteAttempts = 64;
    private const int MaxDirectConnectionAttempts = 64;
    private const int MaxOrthogonalConnectionAttempts = 128;

    public static IReadOnlyList<string> AllocatedIds(EditorCommand command) => command switch
    {
        CreateAuthoredContentCommand create => new[] { create.Item.Id },
        CreateDoorMechanismCommand create => new[] { create.Item.Id },
        CreateRoomCommand create => new[] { create.RoomId },
        CreateConnectionCommand create => new[] { create.ConnectionId, create.CorridorId, create.DoorAId, create.DoorBId },
        _ => Array.Empty<string>()
    };

    public static OperationResult<DungeonDocument> ApplyForAuthoring(DungeonDocument document, EditorCommand command)
    {
        if (command is not SetSplineCorridorRouteCommand and not MoveSplineControlPointCommand
            and not InsertSplineAnchorCommand and not MoveSplineAnchorCommand and not DeleteSplineAnchorCommand)
            return Failure("command.authoring-spline-only", "", "Permissive authoring accepts only spline editing commands.");

        var sourceDiagnostics = document.SchemaVersion < 5
            ? DungeonValidator.Validate(document)
            : document.SchemaVersion >= 5 && document.DocumentState == DungeonDocumentState.Draft
                ? DungeonValidator.ValidateForAuthoring(document)
                : document.SchemaVersion == 6 ? DungeonValidator.Validate(document) : DungeonValidator.ValidateForSimulation(document);
        if (sourceDiagnostics.Count != 0) return OperationResult<DungeonDocument>.Fail(sourceDiagnostics);

        var connectionId = command switch
        {
            SetSplineCorridorRouteCommand set => set.ConnectionId,
            MoveSplineControlPointCommand move => move.ConnectionId,
            InsertSplineAnchorCommand insert => insert.ConnectionId,
            MoveSplineAnchorCommand move => move.ConnectionId,
            DeleteSplineAnchorCommand delete => delete.ConnectionId,
            _ => string.Empty
        };
        var connection = document.Connections.SingleOrDefault(item => item.Id == connectionId);
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connectionId);
        if (connection == null || corridor == null)
            return Failure("route.spline-required", $"connections[{connectionId}].route",
                "Select an existing spline passage before editing its anchors.");

        IReadOnlyList<CubicBezierSegment> segments;
        switch (command)
        {
            case SetSplineCorridorRouteCommand set:
                segments = set.Segments;
                break;
            case MoveSplineControlPointCommand move:
                if (corridor.Route.Mode != CorridorRouteMode.Spline)
                    return Failure("route.spline-control-required", $"connections[{connectionId}].route", "Select a spline passage before moving a tangent.");
                if (!SplineRouteGeometry.TryMoveControlPoint(document, connection, corridor.Route.SplineSegments,
                        move.SpanIndex, move.ControlPointIndex, move.DeltaX2, move.DeltaY2,
                        out segments, out var controlError, move.BreakTangent))
                    return Failure("route.spline-control", $"connections[{connectionId}].route", controlError);
                break;
            case InsertSplineAnchorCommand insert:
                if (corridor.Route.Mode != CorridorRouteMode.Spline)
                    return Failure("route.spline-required", $"connections[{connectionId}].route", "Select a spline passage before adding an anchor.");
                if (!SplineRouteGeometry.TryInsertAnchor(corridor.Route.SplineSegments, insert.SpanIndex,
                        out segments, out var insertError))
                    return Failure("route.spline-anchor-insert", $"connections[{connectionId}].route", insertError);
                break;
            case MoveSplineAnchorCommand move:
                if (corridor.Route.Mode != CorridorRouteMode.Spline)
                    return Failure("route.spline-required", $"connections[{connectionId}].route", "Select a spline passage before moving an anchor.");
                if (!SplineRouteGeometry.TryMoveAnchor(corridor.Route.SplineSegments, move.AnchorIndex,
                        move.DeltaX2, move.DeltaY2, out segments, out var anchorError))
                    return Failure("route.spline-anchor-move", $"connections[{connectionId}].route", anchorError);
                break;
            case DeleteSplineAnchorCommand delete:
                if (corridor.Route.Mode != CorridorRouteMode.Spline)
                    return Failure("route.spline-required", $"connections[{connectionId}].route", "Select a spline passage before removing an anchor.");
                if (!SplineRouteGeometry.TryDeleteAnchor(corridor.Route.SplineSegments, delete.AnchorIndex,
                        out segments, out var deleteError))
                    return Failure("route.spline-anchor-delete", $"connections[{connectionId}].route", deleteError);
                break;
            default:
                return Failure("command.authoring-spline-only", "", "Permissive authoring accepts only spline editing commands.");
        }

        if (corridor.Route.Mode == CorridorRouteMode.Spline
            && corridor.Route.SplineSegments.SequenceEqual(segments))
            return OperationResult<DungeonDocument>.Ok(document);

        if (!SplineRouteGeometry.TryValidateAuthoringStructure(document, connection, segments, out var structureError))
            return Failure("route.spline-structure", $"connections[{connectionId}].route", structureError);

        // The footprint is a safe derived cache in Draft. Refresh it whenever local materialization succeeds;
        // otherwise preserve the previous canonical cache and expose the stale condition to the Inspector.
        var footprint = SplineRouteGeometry.TryMaterialize(document, connection, segments, out var materialized, out _)
            ? materialized
            : corridor.Polygon;
        var updatedCorridor = corridor.WithGeometry(footprint, CorridorRoute.Spline(segments));
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors.Select(item => item.Id == corridor.Id ? updatedCorridor : item),
            document.Doors, 5, SimplePolygonProfile, DungeonDocumentState.Draft);
        var diagnostics = DungeonValidator.ValidateForAuthoring(candidate);
        return diagnostics.Count == 0
            ? OperationResult<DungeonDocument>.Ok(candidate)
            : OperationResult<DungeonDocument>.Fail(diagnostics);
    }

    public static OperationResult<DungeonDocument> PromoteAuthoringDraft(DungeonDocument document)
    {
        if (document.SchemaVersion is not (5 or 6) || document.DocumentState != DungeonDocumentState.Draft)
            return Failure("document.authoring-draft-required", "documentState",
                "Only a schema-5 Draft can be validated and promoted.");
        var structural = DungeonValidator.ValidateForAuthoring(document);
        if (structural.Count != 0) return OperationResult<DungeonDocument>.Fail(structural);

        var updatedCorridors = document.Corridors.ToArray();
        foreach (var corridor in document.Corridors.Where(item => item.Route.Mode == CorridorRouteMode.Spline))
        {
            var connection = document.Connections.Single(item => item.Id == corridor.ConnectionId);
            if (!SplineRouteGeometry.TryMaterialize(document, connection, corridor.Route.SplineSegments,
                    out var polygon, out var error))
                return Failure("route.spline-invalid", $"corridors[{corridor.Id}].route", error);
            var index = Array.FindIndex(updatedCorridors, item => item.Id == corridor.Id);
            updatedCorridors[index] = corridor.WithGeometry(polygon, corridor.Route);
        }

        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, updatedCorridors, document.Doors, 5, SimplePolygonProfile, DungeonDocumentState.Validated);
        var diagnostics = candidate.SchemaVersion == 6 && candidate.DocumentState == DungeonDocumentState.Draft
            ? DungeonValidator.ValidateForAuthoring(candidate) : DungeonValidator.Validate(candidate);
        return diagnostics.Count == 0
            ? OperationResult<DungeonDocument>.Ok(candidate)
            : OperationResult<DungeonDocument>.Fail(diagnostics);
    }

    public static OperationResult<DungeonDocument> Apply(DungeonDocument document, EditorCommand command)
    {
        if (ContentCommandApplier.Handles(command)) return ContentCommandApplier.Apply(document, command);
        if (command is EditRoomLabelCommand label) return EditLabel(document, label);
        if (command is CreateRoomCommand createRoom) return CreateRoom(document, createRoom);
        if (command is SetRoomRoleCommand setRole) return SetRoomRole(document, setRole);
        if (command is MoveRoomCommand moveRoom) return MoveRoom(document, moveRoom);
        if (command is ResizeRoomCommand resizeRoom) return SetRoomPolygon(document, resizeRoom.RoomId, resizeRoom.Polygon);
        if (command is EditRoomVerticesCommand editVertices) return SetRoomPolygon(document, editVertices.RoomId, editVertices.Polygon);
        if (command is DeleteRoomCommand deleteRoom) return DeleteRoom(document, deleteRoom);
        if (command is CreateConnectionCommand createConnection) return CreateConnection(document, createConnection);
        if (command is EditConnectionGeometryCommand editConnection) return EditConnectionGeometry(document, editConnection);
        if (command is MoveDoorCommand moveDoor) return MoveDoor(document, moveDoor);
        if (command is RelocatePortalCommand relocatePortal) return RelocatePortal(document, relocatePortal);
        if (command is SetCorridorRouteCommand setCorridorRoute) return SetCorridorRoute(document, setCorridorRoute);
        if (command is SetSplineCorridorRouteCommand setSplineRoute) return SetSplineCorridorRoute(document, setSplineRoute);
        if (command is ConvertSplineCorridorRouteCommand convertSplineRoute) return ConvertSplineCorridorRoute(document, convertSplineRoute);
        if (command is MoveSplineControlPointCommand moveSplineControl) return MoveSplineControlPoint(document, moveSplineControl);
        if (command is InsertSplineAnchorCommand insertSplineAnchor) return InsertSplineAnchor(document, insertSplineAnchor);
        if (command is MoveSplineAnchorCommand moveSplineAnchor) return MoveSplineAnchor(document, moveSplineAnchor);
        if (command is DeleteSplineAnchorCommand deleteSplineAnchor) return DeleteSplineAnchor(document, deleteSplineAnchor);
        if (command is MoveCorridorBendCommand moveCorridorBend) return MoveCorridorBend(document, moveCorridorBend);
        if (command is MoveCorridorSegmentCommand moveCorridorSegment) return MoveCorridorSegment(document, moveCorridorSegment);
        if (command is DeleteConnectionCommand deleteConnection) return DeleteConnection(document, deleteConnection);
        return Failure("command.unsupported", "", "Command is not supported.");
    }

    private static OperationResult<DungeonDocument> EditLabel(DungeonDocument document, EditRoomLabelCommand command)
    {
        if (!document.Rooms.Any(room => room.Id == command.RoomId))
            return Failure("room.missing", command.RoomId, "Selected room no longer exists.");
        return Validate(document.WithRoomLabelOverride(command.RoomId, command.LabelOverride));
    }

    private static OperationResult<DungeonDocument> CreateRoom(DungeonDocument document, CreateRoomCommand command)
    {
        if (document.Rooms.Any(room => room.Id == command.RoomId))
            return Failure("id.duplicate", command.RoomId, "Room identity is already present.");
        if (document.Floors.Count != 1)
            return Failure("floor.count", "floors", "Room authoring requires one existing floor.");

        var normalized = Normalize(command.Polygon);
        if (!normalized.Success || normalized.Value == null) return OperationResult<DungeonDocument>.Fail(normalized.Diagnostics);
        var room = new RoomModel(command.RoomId, document.Floors[0].Id, normalized.Value, RoomRole.Room, null,
            "studio.room/manual", new RoomContent(command.Label, Array.Empty<string>()), null);
        var candidate = document.WithEditingState(document.Rooms.Append(room), document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, document.Doors, document.SchemaVersion, document.GeometryProfile,
            document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> SetRoomRole(DungeonDocument document, SetRoomRoleCommand command)
    {
        var selected = document.Rooms.SingleOrDefault(room => room.Id == command.RoomId);
        if (selected == null) return Failure("room.missing", command.RoomId, "Room to assign no longer exists.");
        if (command.Role is not RoomRole.Room and not RoomRole.Entrance and not RoomRole.Exit)
            return Failure("room.role-invalid", $"rooms[{command.RoomId}].role", "Room role is not supported.");
        if (selected.Role == command.Role) return OperationResult<DungeonDocument>.Ok(document);

        var entryRoomId = document.EntryRoomId;
        var exitRoomId = document.ExitRoomId;
        if (selected.Role == RoomRole.Entrance && command.Role != RoomRole.Entrance) entryRoomId = string.Empty;
        if (selected.Role == RoomRole.Exit && command.Role != RoomRole.Exit) exitRoomId = string.Empty;
        if (command.Role == RoomRole.Entrance) entryRoomId = selected.Id;
        if (command.Role == RoomRole.Exit) exitRoomId = selected.Id;
        var rooms = document.Rooms.Select(room =>
        {
            var role = room.Id == selected.Id ? command.Role
                : room.Role == command.Role && command.Role is RoomRole.Entrance or RoomRole.Exit
                    ? RoomRole.Room
                    : room.Role;
            return role == room.Role ? room : room.WithRole(role);
        }).ToArray();
        var targetSchema = document.SchemaVersion >= 4 ? 4 : document.SchemaVersion >= 3 ? 3 : 2;
        var candidate = document.WithEditingState(rooms, entryRoomId, exitRoomId, document.Connections,
            document.Corridors, document.Doors, targetSchema,
            SimplePolygonProfile, DungeonDocumentState.Draft);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> MoveRoom(DungeonDocument document, MoveRoomCommand command)
    {
        if (!document.Rooms.Any(room => room.Id == command.RoomId))
            return Failure("room.missing", command.RoomId, "Room to move no longer exists.");
        try
        {
            var room = document.Rooms.Single(item => item.Id == command.RoomId);
            var translated = new PolygonCm(room.Polygon.Vertices.Select(point =>
                new PointCm(checked(point.X + command.DeltaX), checked(point.Y + command.DeltaY))));
            return SetRoomPolygon(document, command.RoomId, translated);
        }
        catch (OverflowException)
        {
            return Failure("geometry.bounds", $"rooms[{command.RoomId}].polygon", "Room translation exceeds the supported coordinate range.");
        }
    }

    private static OperationResult<DungeonDocument> SetRoomPolygon(DungeonDocument document, string roomId, PolygonCm polygon)
    {
        var room = document.Rooms.SingleOrDefault(item => item.Id == roomId);
        if (room == null) return Failure("room.missing", roomId, "Room to edit no longer exists.");
        var normalized = Normalize(polygon);
        if (!normalized.Success || normalized.Value == null) return OperationResult<DungeonDocument>.Fail(normalized.Diagnostics);
        var rooms = document.Rooms.Select(item => item.Id == roomId ? item.WithPolygon(normalized.Value) : item).ToArray();
        var candidate = document.WithEditingState(rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, document.Doors, document.SchemaVersion, document.GeometryProfile,
            document.DocumentState);

        var currentAttempt = PrepareGeometryCandidate(candidate);
        if (!currentAttempt.Success || currentAttempt.Value == null) return OperationResult<DungeonDocument>.Fail(currentAttempt.Diagnostics);
        var initialDiagnostics = DungeonValidator.Validate(currentAttempt.Value);
        if (initialDiagnostics.Count == 0) return OperationResult<DungeonDocument>.Ok(currentAttempt.Value);

        var affected = document.Connections
            .Where(connection => connection.FromRoomId == roomId || connection.ToRoomId == roomId)
            .OrderBy(connection => connection.Id, StringComparer.Ordinal).ToArray();
        if (affected.Length == 0) return OperationResult<DungeonDocument>.Fail(initialDiagnostics);

        var protectedConnection = affected.FirstOrDefault(connection =>
            document.Corridors.SingleOrDefault(corridor => corridor.ConnectionId == connection.Id)?.Route.Mode != CorridorRouteMode.Automatic);
        if (protectedConnection != null && affected.All(connection =>
                document.Corridors.SingleOrDefault(corridor => corridor.ConnectionId == connection.Id)?.Route.Mode != CorridorRouteMode.Automatic))
            return OperationResult<DungeonDocument>.Fail(new Diagnostic("route.protected", $"connections[{protectedConnection.Id}]",
                "This room edit would invalidate a fixed or manually edited passage. Edit that passage explicitly before changing the room."));

        var reroutable = affected.Where(connection =>
                document.Corridors.SingleOrDefault(corridor => corridor.ConnectionId == connection.Id)?.Route.Mode == CorridorRouteMode.Automatic)
            .ToArray();
        if (reroutable.Length == 0) return OperationResult<DungeonDocument>.Fail(initialDiagnostics);

        var attempts = 0;
        var routed = SearchRoutes(currentAttempt.Value, reroutable, 0, ref attempts, out var routeDiagnostics);
        return routed != null
            ? OperationResult<DungeonDocument>.Ok(routed)
            : OperationResult<DungeonDocument>.Fail(protectedConnection != null
                ? new[] { new Diagnostic("route.protected", $"connections[{protectedConnection.Id}]",
                    "This room edit conflicts with a fixed or manually edited passage. Its route was preserved; edit the passage explicitly before changing the room.") }
                : routeDiagnostics.Count == 0
                    ? new[] { new Diagnostic("route.unavailable", $"rooms[{roomId}]", "No valid bounded corridor rebind could preserve this room's connections.") }
                    : routeDiagnostics);
    }

    private static DungeonDocument? SearchRoutes(DungeonDocument candidate, IReadOnlyList<ConnectionModel> affected,
        int index, ref int attempts, out IReadOnlyList<Diagnostic> diagnostics)
    {
        diagnostics = Array.Empty<Diagnostic>();
        if (index == affected.Count)
        {
            var final = PrepareGeometryCandidate(candidate);
            if (!final.Success || final.Value == null) { diagnostics = final.Diagnostics; return null; }
            var validation = DungeonValidator.Validate(final.Value);
            if (validation.Count == 0) return final.Value;
            diagnostics = validation;
            return null;
        }

        if (attempts >= MaxRouteAttempts)
        {
            diagnostics = new[] { new Diagnostic("route.limit", "corridors", "Deterministic route search reached its bounded candidate limit.") };
            return null;
        }

        var connection = affected[index];
        var roomA = candidate.Rooms.SingleOrDefault(room => room.Id == connection.FromRoomId);
        var roomB = candidate.Rooms.SingleOrDefault(room => room.Id == connection.ToRoomId);
        if (roomA == null || roomB == null)
        {
            diagnostics = new[] { new Diagnostic("reference.room", $"connections[{connection.Id}]", "Connection endpoint room is missing.") };
            return null;
        }
        var options = DirectPassageRouter.FindCandidates(roomA, roomB);
        if (options.Count == 0)
        {
            diagnostics = new[] { new Diagnostic("route.unavailable", $"connections[{connection.Id}]", "No direct deterministic route fits the endpoint walls.") };
            return null;
        }

        foreach (var option in options)
        {
            if (attempts++ >= MaxRouteAttempts) break;
            var next = ReplaceRoute(candidate, connection, option);
            if (next == null) continue;
            var result = SearchRoutes(next, affected, index + 1, ref attempts, out diagnostics);
            if (result != null) return result;
        }
        return null;
    }

    private static OperationResult<DungeonDocument> DeleteRoom(DungeonDocument document, DeleteRoomCommand command)
    {
        if (document.RoomTexts.Any(x => x.RoomId == command.RoomId) ||
            document.AuthoredContents.Any(x => x.Owner.Kind == ContentOwnerKind.Room && x.Owner.Id == command.RoomId))
            return Failure("content.room-owned", command.RoomId, "Clear or move authored content before deleting this room.");
        var deleted = document.Rooms.SingleOrDefault(room => room.Id == command.RoomId);
        if (deleted == null) return Failure("room.missing", command.RoomId, "Room to delete no longer exists.");
        if (document.DocumentState == DungeonDocumentState.Validated && document.Rooms.Count <= 2)
            return Failure("rooms.count", "rooms", "A validated dungeon must retain at least two rooms.");

        var affectsEntry = deleted.Id == document.EntryRoomId;
        var affectsExit = deleted.Id == document.ExitRoomId;
        if (affectsEntry && command.ReplacementEntryRoomId == null)
            return Failure("entry.replacement-required", "entryRoomId", "Choose a replacement entrance before deleting this room.");
        if (affectsExit && command.ReplacementExitRoomId == null)
            return Failure("exit.replacement-required", "exitRoomId", "Choose a replacement exit before deleting this room.");
        if (!affectsEntry && command.ReplacementEntryRoomId != null)
            return Failure("entry.replacement-unexpected", "entryRoomId", "An entrance replacement is only valid when deleting the current entrance room.");
        if (!affectsExit && command.ReplacementExitRoomId != null)
            return Failure("exit.replacement-unexpected", "exitRoomId", "An exit replacement is only valid when deleting the current exit room.");

        var remainingRooms = document.Rooms.Where(room => room.Id != command.RoomId).ToArray();
        var entryRoomId = affectsEntry ? command.ReplacementEntryRoomId! : document.EntryRoomId;
        var exitRoomId = affectsExit ? command.ReplacementExitRoomId! : document.ExitRoomId;
        var remainingIds = remainingRooms.Select(room => room.Id).ToHashSet(StringComparer.Ordinal);
        if (!string.IsNullOrEmpty(entryRoomId) && !remainingIds.Contains(entryRoomId))
            return Failure("entry.replacement-invalid", "entryRoomId", "Replacement entrance must be a remaining room.");
        if (!string.IsNullOrEmpty(exitRoomId) && !remainingIds.Contains(exitRoomId))
            return Failure("exit.replacement-invalid", "exitRoomId", "Replacement exit must be a remaining room.");
        if (!string.IsNullOrEmpty(entryRoomId) && entryRoomId == exitRoomId)
            return Failure("entry-exit.same", "exitRoomId", "Entrance and exit replacements must be distinct rooms.");

        var reassignedRooms = remainingRooms.Select(room =>
        {
            if (room.Id == entryRoomId) return room.WithRole(RoomRole.Entrance);
            if (room.Id == exitRoomId) return room.WithRole(RoomRole.Exit);
            return room.Role is RoomRole.Entrance or RoomRole.Exit ? room.WithRole(RoomRole.Room) : room;
        }).ToArray();

        var removedConnectionIds = document.Connections
            .Where(connection => connection.FromRoomId == command.RoomId || connection.ToRoomId == command.RoomId)
            .Select(connection => connection.Id).ToHashSet(StringComparer.Ordinal);
        var removedCorridorIds = document.Corridors.Where(corridor => removedConnectionIds.Contains(corridor.ConnectionId))
            .Select(corridor => corridor.Id).ToHashSet(StringComparer.Ordinal);
        var candidate = document.WithEditingState(reassignedRooms, entryRoomId, exitRoomId,
            document.Connections.Where(connection => !removedConnectionIds.Contains(connection.Id)),
            document.Corridors.Where(corridor => !removedCorridorIds.Contains(corridor.Id)),
            document.Doors.Where(door => !removedCorridorIds.Contains(door.CorridorId) && door.RoomId != command.RoomId),
            document.SchemaVersion, document.GeometryProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> CreateConnection(DungeonDocument document, CreateConnectionCommand command)
    {
        if (command.RoomAId == command.RoomBId) return Failure("connection.self", "connections", "A connection requires two distinct rooms.");
        var roomA = document.Rooms.SingleOrDefault(room => room.Id == command.RoomAId);
        var roomB = document.Rooms.SingleOrDefault(room => room.Id == command.RoomBId);
        if (roomA == null || roomB == null) return Failure("reference.room", "connections", "Both endpoint rooms must exist.");
        if (roomA.FloorId != roomB.FloorId) return Failure("connection.floor", "connections", "This slice supports connections on one shared floor.");

        IReadOnlyList<Diagnostic> lastErrors = Array.Empty<Diagnostic>();
        var directOptions = DirectPassageRouter.FindCandidates(roomA, roomB);
        foreach (var route in directOptions.Take(MaxDirectConnectionAttempts))
        {
            var checkedRoute = BuildConnectionRoute(document, command, roomA, roomB, route);
            if (checkedRoute.Success) return checkedRoute;
            lastErrors = checkedRoute.Diagnostics;
        }

        // Keep the common aligned-wall case cheap. The visibility graph is a bounded fallback
        // only after every direct portal route failed the same physical validators used at commit.
        var orthogonalOptions = OrthogonalPassageRouter.FindCandidates(document, roomA, roomB);
        foreach (var route in orthogonalOptions.Take(MaxOrthogonalConnectionAttempts))
        {
            var checkedRoute = BuildConnectionRoute(document, command, roomA, roomB, route);
            if (checkedRoute.Success) return checkedRoute;
            lastErrors = checkedRoute.Diagnostics;
        }
        return lastErrors.Count == 0
            ? Failure("route.unavailable", "connections", "No supported bounded orthogonal route fits the selected rooms and available space.")
            : OperationResult<DungeonDocument>.Fail(lastErrors);
    }

    private static OperationResult<DungeonDocument> BuildConnectionRoute(DungeonDocument document,
        CreateConnectionCommand command, RoomModel roomA, RoomModel roomB, DirectPassageRoute route)
    {
        var from = string.CompareOrdinal(command.RoomAId, command.RoomBId) < 0 ? command.RoomAId : command.RoomBId;
        var to = string.CompareOrdinal(command.RoomAId, command.RoomBId) < 0 ? command.RoomBId : command.RoomAId;
        var connection = new ConnectionModel(command.ConnectionId, from, to);
        var path = roomA.Id == from ? route.CenterLine : route.CenterLine.Reverse().ToArray();
        var corridor = new CorridorModel(command.CorridorId, command.ConnectionId, roomA.FloorId, route.CorridorPolygon,
            CorridorRoute.Automatic(path.Skip(1).Take(path.Count - 2)));
        var doorA = new DoorModel(command.DoorAId, roomA.Id, corridor.Id, roomA.FloorId,
            Ordered(route.RoomADoorA, route.RoomADoorB).A, Ordered(route.RoomADoorA, route.RoomADoorB).B, "studio.door/opening");
        var doorB = new DoorModel(command.DoorBId, roomB.Id, corridor.Id, roomB.FloorId,
            Ordered(route.RoomBDoorA, route.RoomBDoorB).A, Ordered(route.RoomBDoorA, route.RoomBDoorB).B, "studio.door/opening");
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections.Append(connection), document.Corridors.Append(corridor), document.Doors.Append(doorA).Append(doorB),
            document.SchemaVersion, document.GeometryProfile, document.DocumentState);
        var checkedCandidate = PrepareGeometryCandidate(candidate);
        if (!checkedCandidate.Success || checkedCandidate.Value == null)
            return OperationResult<DungeonDocument>.Fail(checkedCandidate.Diagnostics);
        var errors = DungeonValidator.Validate(checkedCandidate.Value);
        if (errors.Count != 0) return OperationResult<DungeonDocument>.Fail(errors);

        // Manual connection creation prefers a spline only when it can be seeded and fully
        // validated against the same physical document. Generator output remains untouched.
        if (command.PreferSpline && SplineRouteGeometry.TryCreateInitialRoute(checkedCandidate.Value, connection,
                out var splineSegments, out _))
        {
            var spline = SetSplineCorridorRoute(checkedCandidate.Value,
                new SetSplineCorridorRouteCommand(connection.Id, splineSegments));
            if (spline.Success && spline.Value != null) return spline;
        }
        return OperationResult<DungeonDocument>.Ok(checkedCandidate.Value);
    }

    private static OperationResult<DungeonDocument> EditConnectionGeometry(DungeonDocument document, EditConnectionGeometryCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        if (corridor == null) return Failure("corridor.missing", command.ConnectionId, "Connection has no physical corridor to edit.");
        if (corridor.Route.Mode == CorridorRouteMode.Spline)
            return Failure("route.spline-command-required", $"connections[{command.ConnectionId}].route",
                "This passage uses a spline. Polygon geometry edits cannot replace its authored controls.");
        if (command.Doors.Count != 2 || command.Doors.Select(door => door.RoomId).Distinct(StringComparer.Ordinal).Count() != 2
            || !command.Doors.Any(door => door.RoomId == connection.FromRoomId)
            || !command.Doors.Any(door => door.RoomId == connection.ToRoomId))
            return Failure("door.count", command.ConnectionId, "Supply one edited door segment for each endpoint room.");

        var normalized = Normalize(command.CorridorPolygon);
        if (!normalized.Success || normalized.Value == null) return OperationResult<DungeonDocument>.Fail(normalized.Diagnostics);
        var updatedCorridor = corridor.WithGeometry(normalized.Value, CorridorRoute.Fixed());
        var geometryByRoom = command.Doors.ToDictionary(door => door.RoomId, StringComparer.Ordinal);
        var existingDoors = document.Doors.Where(door => door.CorridorId == corridor.Id).ToArray();
        if (existingDoors.Length != 2) return Failure("door.count", command.ConnectionId, "Connection must have exactly two existing doors before editing.");
        var updatedDoors = document.Doors.Select(door =>
        {
            if (door.CorridorId != corridor.Id) return door;
            var edit = geometryByRoom[door.RoomId];
            var ordered = Ordered(edit.A, edit.B);
            return new DoorModel(door.Id, door.RoomId, door.CorridorId, door.FloorId, ordered.A, ordered.B, door.DoorDefinitionId);
        }).ToArray();
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors.Select(item => item.Id == corridor.Id ? updatedCorridor : item), updatedDoors,
            document.SchemaVersion >= 4 ? 4 : 3, SimplePolygonProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> MoveDoor(DungeonDocument document, MoveDoorCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        if (corridor == null) return Failure("corridor.missing", command.ConnectionId, "Connection has no physical corridor to edit.");
        if (corridor.Route.Mode == CorridorRouteMode.Spline)
            return Failure("route.spline-relocation-unavailable", $"connections[{command.ConnectionId}].route",
                "This spline passage cannot move a portal yet. Its authored curve and portal are unchanged.");
        var door = document.Doors.SingleOrDefault(item => item.Id == command.DoorId && item.CorridorId == corridor.Id);
        if (door == null) return Failure("door.missing", command.DoorId, "Door handle no longer exists on this connection.");
        var vertical = door.A.X == door.B.X && door.A.Y != door.B.Y;
        var horizontal = door.A.Y == door.B.Y && door.A.X != door.B.X;
        if ((!vertical && !horizontal) || vertical && command.DeltaX != 0 || horizontal && command.DeltaY != 0)
            return Failure("door.handle-axis", command.DoorId, "A door handle can only slide along its straight room boundary.");

        try
        {
            var movedA = new PointCm(checked(door.A.X + command.DeltaX), checked(door.A.Y + command.DeltaY));
            var movedB = new PointCm(checked(door.B.X + command.DeltaX), checked(door.B.Y + command.DeltaY));
            var vertices = corridor.Polygon.Vertices.ToArray();
            var indexA = Array.IndexOf(vertices, door.A);
            var indexB = Array.IndexOf(vertices, door.B);
            if (indexA < 0 || indexB < 0)
                return Failure("door.handle-unsupported", command.DoorId, "This opening is not at corridor polygon vertices; use the passage geometry fields to edit it.");
            vertices[indexA] = movedA;
            vertices[indexB] = movedB;
            var normalized = Normalize(new PolygonCm(vertices));
            if (!normalized.Success || normalized.Value == null) return OperationResult<DungeonDocument>.Fail(normalized.Diagnostics);
            var updatedCorridor = corridor.WithGeometry(normalized.Value, CorridorRoute.Fixed());
            var ordered = Ordered(movedA, movedB);
            var updatedDoors = document.Doors.Select(item => item.Id == door.Id
                ? new DoorModel(item.Id, item.RoomId, item.CorridorId, item.FloorId, ordered.A, ordered.B, item.DoorDefinitionId)
                : item).ToArray();
            var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
                document.Connections, document.Corridors.Select(item => item.Id == corridor.Id ? updatedCorridor : item), updatedDoors,
                document.SchemaVersion >= 4 ? 4 : 3, SimplePolygonProfile, document.DocumentState);
            return ValidateGeometryCandidate(candidate);
        }
        catch (OverflowException)
        {
            return Failure("geometry.bounds", $"doors[{door.Id}]", "Door translation exceeds the supported coordinate range.");
        }
    }

    private static OperationResult<DungeonDocument> RelocatePortal(DungeonDocument document, RelocatePortalCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        if (corridor == null) return Failure("corridor.missing", command.ConnectionId, "Connection has no physical corridor to edit.");
        var movingDoor = document.Doors.SingleOrDefault(item => item.Id == command.DoorId && item.CorridorId == corridor.Id);
        if (movingDoor == null) return Failure("door.missing", command.DoorId, "Door handle no longer exists on this connection.");
        var room = document.Rooms.SingleOrDefault(item => item.Id == movingDoor.RoomId);
        if (room == null || movingDoor.RoomId != connection.FromRoomId && movingDoor.RoomId != connection.ToRoomId)
            return Failure("door.room", command.DoorId, "The selected portal must belong to one endpoint room of this connection.");
        if (!OrthogonalPassageRouter.TrySnapPortalToWall(room, command.Target, out var snapped, out var snapError))
            return Failure("portal.wall-unavailable", $"doors[{command.DoorId}]", snapError);

        var ordered = Ordered(snapped.A, snapped.B);
        if (movingDoor.A == ordered.A && movingDoor.B == ordered.B)
            return OperationResult<DungeonDocument>.Ok(document);

        var updatedDoorGeometry = new DoorSegmentGeometry(movingDoor.RoomId, ordered.A, ordered.B);
        var doorsWithTarget = document.Doors.Select(door => door.Id == movingDoor.Id
            ? new DoorModel(door.Id, door.RoomId, door.CorridorId, door.FloorId, ordered.A, ordered.B, door.DoorDefinitionId)
            : door).ToArray();
        var targetPortalDocument = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, doorsWithTarget, document.SchemaVersion,
            document.GeometryProfile, document.DocumentState);

        if (corridor.Route.Mode == CorridorRouteMode.Spline)
        {
            var localFailure = "The nearby spline adjustment did not fit the physical geometry rules.";
            foreach (var tangentScale in new[] { 100, 75, 125, 50, 150, 200 })
            {
                if (!SplineRouteGeometry.TryAdaptRelocatedPortal(targetPortalDocument, connection, movingDoor.Id,
                        out var adaptedSegments, out var adaptedPolygon, out var adaptError, tangentScale))
                {
                    if (tangentScale == 100 && !string.IsNullOrWhiteSpace(adaptError)) localFailure = adaptError;
                    continue;
                }
                var adaptedCorridor = corridor.WithGeometry(adaptedPolygon, CorridorRoute.Spline(adaptedSegments));
                var adaptedCandidate = targetPortalDocument.WithEditingState(targetPortalDocument.Rooms,
                    targetPortalDocument.EntryRoomId, targetPortalDocument.ExitRoomId, targetPortalDocument.Connections,
                    targetPortalDocument.Corridors.Select(item => item.Id == corridor.Id ? adaptedCorridor : item),
                    targetPortalDocument.Doors, 4, SimplePolygonProfile, targetPortalDocument.DocumentState);
                var localResult = ValidateGeometryCandidate(adaptedCandidate);
                if (localResult.Success) return localResult;
                if (tangentScale == 100)
                    localFailure = localResult.Diagnostics.FirstOrDefault()?.Message ?? localFailure;
            }

            var repairFailure = "The obstacle-aware route planner found no fixed-portal route.";
            string? blockedRepairDiagnostic = null;
            foreach (var repairCenterLine in CorridorRouteGeometry.FindOrthogonalPathCandidatesForExistingPortals(
                         targetPortalDocument, connection))
            {
                if (!SplineRouteGeometry.TryCreateFromOrthogonalCenterLine(targetPortalDocument, connection,
                        repairCenterLine, out var repairSegments, out var repairPolygon, out var repairError))
                {
                    repairFailure = "A fixed-portal route could not be smoothed within the physical spline limits: " + repairError;
                    continue;
                }

                var repairedCorridor = corridor.WithGeometry(repairPolygon, CorridorRoute.Spline(repairSegments));
                var repairedCandidate = targetPortalDocument.WithEditingState(targetPortalDocument.Rooms,
                    targetPortalDocument.EntryRoomId, targetPortalDocument.ExitRoomId, targetPortalDocument.Connections,
                    targetPortalDocument.Corridors.Select(item => item.Id == corridor.Id ? repairedCorridor : item),
                    targetPortalDocument.Doors, 4, SimplePolygonProfile, targetPortalDocument.DocumentState);
                var repairResult = ValidateGeometryCandidate(repairedCandidate);
                if (repairResult.Success) return repairResult;
                blockedRepairDiagnostic = repairResult.Diagnostics.FirstOrDefault()?.Message ?? "unknown obstacle";
            }

            if (blockedRepairDiagnostic != null)
                return Failure("route.spline-reconnect-blocked", $"connections[{connection.Id}].route",
                    "The local curve was blocked (" + localFailure + "). Bounded alternative routes were found but intersect another physical constraint ("
                    + blockedRepairDiagnostic + "). The original route and portal are unchanged.");

            return Failure("route.spline-reconnect-exhausted", $"connections[{connection.Id}].route",
                "The local curve adjustment was blocked (" + localFailure
                + "). " + repairFailure + " No valid route was found within the supported bounded search of at most "
                + SplineRouteGeometry.MaximumSpans + " spline spans; the original route and portal are unchanged.");
        }

        if (corridor.Route.Mode == CorridorRouteMode.Manual)
            return RelocatePreservingManualRoute(document, targetPortalDocument, connection, corridor, movingDoor,
                updatedDoorGeometry, corridor.Route.Bends, "route.manual-relocation");

        if (corridor.Route.Mode == CorridorRouteMode.Fixed)
        {
            if (!CorridorRouteGeometry.TryGetCenterLine(document, connection, out var fixedCenterLine))
                return Failure("route.fixed-relocation", $"connections[{connection.Id}].route",
                    "The existing fixed corridor has no recoverable orthogonal centerline. Edit its route explicitly before moving the portal.");
            var fixedBends = fixedCenterLine.Skip(1).Take(fixedCenterLine.Count - 2).ToArray();
            return RelocatePreservingManualRoute(document, targetPortalDocument, connection, corridor, movingDoor,
                updatedDoorGeometry, fixedBends, "route.fixed-relocation");
        }

        IReadOnlyList<Diagnostic> lastErrors = Array.Empty<Diagnostic>();
        if (CorridorRouteGeometry.TryMaterialize(targetPortalDocument, connection, corridor.Route.Bends,
            out var adjustedAutomaticPath, out var automaticRouteError))
        {
            var preservedAutomatic = BuildRelocatedPortalCandidate(document, corridor, movingDoor, updatedDoorGeometry,
                adjustedAutomaticPath, corridor.Route.Bends, CorridorRouteMode.Automatic);
            if (preservedAutomatic.Success) return preservedAutomatic;
            lastErrors = preservedAutomatic.Diagnostics;
        }
        else
        {
            lastErrors = new[] { new Diagnostic("route.invalid", $"connections[{connection.Id}].route", automaticRouteError) };
        }

        var oppositeDoor = doorsWithTarget.Single(door => door.CorridorId == corridor.Id && door.Id != movingDoor.Id);
        var fromRoom = document.Rooms.Single(item => item.Id == connection.FromRoomId);
        var toRoom = document.Rooms.Single(item => item.Id == connection.ToRoomId);
        var fromDoor = movingDoor.RoomId == connection.FromRoomId
            ? updatedDoorGeometry
            : new DoorSegmentGeometry(oppositeDoor.RoomId, oppositeDoor.A, oppositeDoor.B);
        var toDoor = movingDoor.RoomId == connection.ToRoomId
            ? updatedDoorGeometry
            : new DoorSegmentGeometry(oppositeDoor.RoomId, oppositeDoor.A, oppositeDoor.B);
        var ignored = new HashSet<string>(StringComparer.Ordinal) { connection.Id };
        var routes = OrthogonalPassageRouter.FindRouteBetweenPortals(document, fromRoom, fromDoor, toRoom, toDoor, ignored);
        foreach (var route in routes)
        {
            var bends = route.CenterLine.Skip(1).Take(route.CenterLine.Count - 2).ToArray();
            var validated = BuildRelocatedPortalCandidate(document, corridor, movingDoor, updatedDoorGeometry,
                route.CorridorPolygon, bends, CorridorRouteMode.Automatic);
            if (validated.Success) return validated;
            lastErrors = validated.Diagnostics;
        }

        return lastErrors.Count == 0
            ? Failure("route.unavailable", $"connections[{connection.Id}].route",
                "No collision-free route can reach the relocated portal while preserving the other endpoint.")
            : OperationResult<DungeonDocument>.Fail(lastErrors);
    }

    private static OperationResult<DungeonDocument> RelocatePreservingManualRoute(DungeonDocument document,
        DungeonDocument targetPortalDocument, ConnectionModel connection, CorridorModel corridor, DoorModel movingDoor,
        DoorSegmentGeometry targetPortal, IReadOnlyList<PointCm> originalBends, string failureCode)
    {
        if (CorridorRouteGeometry.TryMaterialize(targetPortalDocument, connection, originalBends,
            out var unchangedRoutePath, out _))
        {
            var unchangedRoute = BuildRelocatedPortalCandidate(document, corridor, movingDoor, targetPortal,
                unchangedRoutePath, originalBends, CorridorRouteMode.Manual);
            if (unchangedRoute.Success) return unchangedRoute;
        }

        var room = document.Rooms.Single(item => item.Id == movingDoor.RoomId);
        foreach (var adaptedBends in BuildLocalManualRouteAdaptations(connection, movingDoor, room, targetPortal, originalBends))
        {
            if (!CorridorRouteGeometry.TryMaterialize(targetPortalDocument, connection, adaptedBends,
                out var adaptedPath, out _)) continue;
            var adapted = BuildRelocatedPortalCandidate(document, corridor, movingDoor, targetPortal,
                adaptedPath, adaptedBends, CorridorRouteMode.Manual);
            if (adapted.Success) return adapted;
        }

        var message = failureCode == "route.fixed-relocation"
            ? "The fixed corridor cannot be connected to the relocated portal while preserving its existing path. No automatic replacement was applied."
            : "No valid orthogonal endpoint connector can preserve the manually edited route. The passage and portal are unchanged.";
        return Failure(failureCode, $"connections[{connection.Id}].route", message);
    }

    private static IEnumerable<IReadOnlyList<PointCm>> BuildLocalManualRouteAdaptations(ConnectionModel connection,
        DoorModel movingDoor, RoomModel room, DoorSegmentGeometry targetPortal, IReadOnlyList<PointCm> originalBends)
    {
        if (originalBends.Count == 0
            || !OrthogonalPassageRouter.TryGetPortalClearancePoint(room, targetPortal, out _, out var clearancePoint))
            yield break;

        var movedAtEnd = movingDoor.RoomId == connection.ToRoomId;
        var endpointOrder = movedAtEnd ? originalBends.Reverse().ToArray() : originalBends.ToArray();
        var join = endpointOrder[0];
        var elbows = new[]
        {
            new PointCm(join.X, clearancePoint.Y),
            new PointCm(clearancePoint.X, join.Y)
        }.Distinct().OrderBy(point => point.X).ThenBy(point => point.Y);
        foreach (var elbow in elbows)
        {
            var endpointOrderBends = new List<PointCm> { clearancePoint };
            if (elbow != clearancePoint && elbow != join) endpointOrderBends.Add(elbow);
            if (join != endpointOrderBends[^1]) endpointOrderBends.Add(join);
            endpointOrderBends.AddRange(endpointOrder.Skip(1));
            var fromToOrderBends = movedAtEnd
                ? endpointOrderBends.AsEnumerable().Reverse().ToArray()
                : endpointOrderBends.ToArray();
            yield return Array.AsReadOnly(fromToOrderBends);
        }
    }

    private static OperationResult<DungeonDocument> BuildRelocatedPortalCandidate(DungeonDocument document, CorridorModel corridor,
        DoorModel movingDoor, DoorSegmentGeometry portal, PolygonCm polygon, IReadOnlyList<PointCm> bends,
        CorridorRouteMode routeMode)
    {
        var normalized = Normalize(polygon);
        if (!normalized.Success || normalized.Value == null)
            return OperationResult<DungeonDocument>.Fail(normalized.Diagnostics);
        var route = routeMode == CorridorRouteMode.Automatic
            ? CorridorRoute.Automatic(bends)
            : CorridorRoute.Manual(bends);
        var updatedCorridor = corridor.WithGeometry(normalized.Value, route);
        var doorOrder = Ordered(portal.A, portal.B);
        var updatedDoors = document.Doors.Select(door => door.Id == movingDoor.Id
            ? new DoorModel(door.Id, door.RoomId, door.CorridorId, door.FloorId,
                doorOrder.A, doorOrder.B, door.DoorDefinitionId)
            : door).ToArray();
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections,
            document.Corridors.Select(item => item.Id == corridor.Id ? updatedCorridor : item),
            updatedDoors, document.SchemaVersion >= 4 ? 4 : 3, document.GeometryProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> DeleteConnection(DungeonDocument document, DeleteConnectionCommand command)
    {
        if (!document.Connections.Any(connection => connection.Id == command.ConnectionId))
            return Failure("connection.missing", command.ConnectionId, "Connection to delete no longer exists.");
        var corridorIds = document.Corridors.Where(corridor => corridor.ConnectionId == command.ConnectionId)
            .Select(corridor => corridor.Id).ToHashSet(StringComparer.Ordinal);
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections.Where(connection => connection.Id != command.ConnectionId),
            document.Corridors.Where(corridor => corridor.ConnectionId != command.ConnectionId),
            document.Doors.Where(door => !corridorIds.Contains(door.CorridorId)),
            document.SchemaVersion, document.GeometryProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> SetCorridorRoute(DungeonDocument document, SetCorridorRouteCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        if (document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id)?.Route.Mode == CorridorRouteMode.Spline)
            return Failure("route.spline-command-required", $"connections[{command.ConnectionId}].route",
                "This passage uses a spline. Orthogonal bend editing cannot replace its authored controls.");
        if (!CorridorRouteGeometry.TryMaterialize(document, connection, command.Bends, out var polygon, out var error))
            return Failure("route.invalid", $"connections[{command.ConnectionId}].route", error);
        var corridor = document.Corridors.Single(item => item.ConnectionId == connection.Id);
        var updated = corridor.WithGeometry(polygon, CorridorRoute.Manual(command.Bends));
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors.Select(item => item.Id == corridor.Id ? updated : item), document.Doors,
            document.SchemaVersion >= 4 ? 4 : 3, SimplePolygonProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> SetSplineCorridorRoute(DungeonDocument document,
        SetSplineCorridorRouteCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        if (!SplineRouteGeometry.TryMaterialize(document, connection, command.Segments, out var polygon, out var error))
            return Failure("route.spline-invalid", $"connections[{command.ConnectionId}].route", error);
        var corridor = document.Corridors.Single(item => item.ConnectionId == connection.Id);
        var updated = corridor.WithGeometry(polygon, CorridorRoute.Spline(command.Segments));
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors.Select(item => item.Id == corridor.Id ? updated : item), document.Doors,
            4, SimplePolygonProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> ConvertSplineCorridorRoute(DungeonDocument document,
        ConvertSplineCorridorRouteCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == command.ConnectionId);
        if (connection == null || corridor?.Route.Mode != CorridorRouteMode.Spline)
            return Failure("route.spline-conversion-required", $"connections[{command.ConnectionId}].route",
                "Select a spline passage before converting it to an orthogonal route.");
        if (!CorridorRouteGeometry.TryMaterialize(document, connection, command.Bends,
                out var polygon, out var error, allowSplineRouteReplacement: true))
            return Failure("route.spline-conversion", $"connections[{command.ConnectionId}].route", error);
        var updated = corridor.WithGeometry(polygon, CorridorRoute.Manual(command.Bends));
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors.Select(item => item.Id == corridor.Id ? updated : item),
            document.Doors, Math.Max(4, document.SchemaVersion), SimplePolygonProfile, document.DocumentState);
        return ValidateGeometryCandidate(candidate);
    }

    private static OperationResult<DungeonDocument> MoveSplineControlPoint(DungeonDocument document,
        MoveSplineControlPointCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        if (corridor == null) return Failure("corridor.missing", command.ConnectionId, "Connection has no physical corridor to edit.");
        if (corridor.Route.Mode != CorridorRouteMode.Spline)
            return Failure("route.spline-control-required", $"connections[{command.ConnectionId}].route",
                "Select a spline passage before moving a spline control point.");
        if (!SplineRouteGeometry.TryMoveControlPoint(document, connection, corridor.Route.SplineSegments,
                command.SpanIndex, command.ControlPointIndex, command.DeltaX2, command.DeltaY2,
                out var segments, out var error, command.BreakTangent))
            return Failure("route.spline-control", $"connections[{command.ConnectionId}].route", error);
        return SetSplineCorridorRoute(document, new SetSplineCorridorRouteCommand(connection.Id, segments));
    }

    private static OperationResult<DungeonDocument> InsertSplineAnchor(DungeonDocument document,
        InsertSplineAnchorCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == command.ConnectionId);
        if (connection == null || corridor?.Route.Mode != CorridorRouteMode.Spline)
            return Failure("route.spline-required", $"connections[{command.ConnectionId}].route",
                "Select a spline passage before adding a control point.");
        if (!SplineRouteGeometry.TryInsertAnchor(corridor.Route.SplineSegments, command.SpanIndex,
                out var segments, out var error))
            return Failure("route.spline-anchor-insert", $"connections[{command.ConnectionId}].route", error);
        return SetSplineCorridorRoute(document, new SetSplineCorridorRouteCommand(connection.Id, segments));
    }

    private static OperationResult<DungeonDocument> MoveSplineAnchor(DungeonDocument document,
        MoveSplineAnchorCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == command.ConnectionId);
        if (connection == null || corridor?.Route.Mode != CorridorRouteMode.Spline)
            return Failure("route.spline-required", $"connections[{command.ConnectionId}].route",
                "Select a spline passage before moving an anchor.");
        if (!SplineRouteGeometry.TryMoveAnchor(corridor.Route.SplineSegments, command.AnchorIndex,
                command.DeltaX2, command.DeltaY2, out var segments, out var error))
            return Failure("route.spline-anchor-move", $"connections[{command.ConnectionId}].route", error);
        return SetSplineCorridorRoute(document, new SetSplineCorridorRouteCommand(connection.Id, segments));
    }

    private static OperationResult<DungeonDocument> DeleteSplineAnchor(DungeonDocument document,
        DeleteSplineAnchorCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == command.ConnectionId);
        if (connection == null || corridor?.Route.Mode != CorridorRouteMode.Spline)
            return Failure("route.spline-required", $"connections[{command.ConnectionId}].route",
                "Select a spline passage before removing a control point.");
        if (!SplineRouteGeometry.TryDeleteAnchor(corridor.Route.SplineSegments, command.AnchorIndex,
                out var segments, out var error))
            return Failure("route.spline-anchor-delete", $"connections[{command.ConnectionId}].route", error);
        return SetSplineCorridorRoute(document, new SetSplineCorridorRouteCommand(connection.Id, segments));
    }

    private static OperationResult<DungeonDocument> MoveCorridorBend(DungeonDocument document, MoveCorridorBendCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        if (document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id)?.Route.Mode == CorridorRouteMode.Spline)
            return Failure("route.spline-command-required", $"connections[{command.ConnectionId}].route",
                "This passage uses spline controls; orthogonal bend movement is unavailable.");
        if (!CorridorRouteGeometry.TryGetCenterLine(document, connection, out var centerLine) || centerLine.Count < 3)
            return Failure("route.control-missing", $"connections[{command.ConnectionId}].route", "This passage has no editable interior control point. Add a bend in the passage inspector first.");
        var bendIndex = command.BendIndex;
        if (bendIndex < 0 || bendIndex >= centerLine.Count - 2)
            return Failure("route.control-missing", $"connections[{command.ConnectionId}].route.bends", "The selected path control point no longer exists.");
        try
        {
            var bends = centerLine.Skip(1).Take(centerLine.Count - 2).ToArray();
            bends[bendIndex] = new PointCm(checked(bends[bendIndex].X + command.DeltaX), checked(bends[bendIndex].Y + command.DeltaY));
            return SetCorridorRoute(document, new SetCorridorRouteCommand(connection.Id, bends));
        }
        catch (OverflowException)
        {
            return Failure("geometry.bounds", $"connections[{command.ConnectionId}].route", "Path control movement exceeds the supported coordinate range.");
        }
    }

    private static OperationResult<DungeonDocument> MoveCorridorSegment(DungeonDocument document, MoveCorridorSegmentCommand command)
    {
        var connection = document.Connections.SingleOrDefault(item => item.Id == command.ConnectionId);
        if (connection == null) return Failure("connection.missing", command.ConnectionId, "Connection to edit no longer exists.");
        if (document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id)?.Route.Mode == CorridorRouteMode.Spline)
            return Failure("route.spline-command-required", $"connections[{command.ConnectionId}].route",
                "This passage uses spline controls; orthogonal segment movement is unavailable.");
        if (!CorridorRouteGeometry.TryGetCenterLine(document, connection, out var centerLine) || centerLine.Count < 4)
            return Failure("route.segment-missing", $"connections[{command.ConnectionId}].route", "This passage has no movable interior segment. Add at least two path bends in the passage inspector first.");
        var segment = command.SegmentIndex;
        if (segment <= 0 || segment >= centerLine.Count - 2)
            return Failure("route.segment-missing", $"connections[{command.ConnectionId}].route", "Only interior passage segments can move; endpoint portals stay fixed.");
        var a = centerLine[segment];
        var b = centerLine[segment + 1];
        if ((a.X == b.X && (command.DeltaY != 0 || command.DeltaX == 0))
            || (a.Y == b.Y && (command.DeltaX != 0 || command.DeltaY == 0))
            || (a.X != b.X && a.Y != b.Y))
            return Failure("route.segment-axis", $"connections[{command.ConnectionId}].route", "Move an interior segment perpendicular to its direction while keeping the path orthogonal.");
        try
        {
            var bends = centerLine.Skip(1).Take(centerLine.Count - 2).ToArray();
            bends[segment - 1] = new PointCm(checked(bends[segment - 1].X + command.DeltaX), checked(bends[segment - 1].Y + command.DeltaY));
            bends[segment] = new PointCm(checked(bends[segment].X + command.DeltaX), checked(bends[segment].Y + command.DeltaY));
            return SetCorridorRoute(document, new SetCorridorRouteCommand(connection.Id, bends));
        }
        catch (OverflowException)
        {
            return Failure("geometry.bounds", $"connections[{command.ConnectionId}].route", "Path segment movement exceeds the supported coordinate range.");
        }
    }

    private static DungeonDocument? ReplaceRoute(DungeonDocument document, ConnectionModel connection, DirectPassageRoute route)
    {
        var corridor = document.Corridors.SingleOrDefault(item => item.ConnectionId == connection.Id);
        if (corridor == null) return null;
        var roomA = document.Rooms.Single(item => item.Id == connection.FromRoomId);
        var roomB = document.Rooms.Single(item => item.Id == connection.ToRoomId);
        var doors = document.Doors.Where(door => door.CorridorId == corridor.Id).ToArray();
        var doorA = doors.SingleOrDefault(door => door.RoomId == roomA.Id);
        var doorB = doors.SingleOrDefault(door => door.RoomId == roomB.Id);
        if (doorA == null || doorB == null || doors.Length != 2) return null;
        var orderedA = Ordered(route.RoomADoorA, route.RoomADoorB);
        var orderedB = Ordered(route.RoomBDoorA, route.RoomBDoorB);
        var updatedDoors = document.Doors.Select(door => door.Id == doorA.Id
            ? new DoorModel(door.Id, door.RoomId, door.CorridorId, door.FloorId, orderedA.A, orderedA.B, door.DoorDefinitionId)
            : door.Id == doorB.Id
                ? new DoorModel(door.Id, door.RoomId, door.CorridorId, door.FloorId, orderedB.A, orderedB.B, door.DoorDefinitionId)
                : door).ToArray();
        var updatedCorridors = document.Corridors.Select(item => item.Id == corridor.Id
            ? item.WithGeometry(route.CorridorPolygon, CorridorRoute.Automatic(route.CenterLine.Skip(1).Take(route.CenterLine.Count - 2)))
            : item).ToArray();
        return document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, updatedCorridors, updatedDoors, document.SchemaVersion, document.GeometryProfile, document.DocumentState);
    }

    private static OperationResult<DungeonDocument> ValidateGeometryCandidate(DungeonDocument candidate)
    {
        var prepared = PrepareGeometryCandidate(candidate);
        if (!prepared.Success || prepared.Value == null) return OperationResult<DungeonDocument>.Fail(prepared.Diagnostics);
        return Validate(prepared.Value);
    }

    private static OperationResult<DungeonDocument> PrepareGeometryCandidate(DungeonDocument candidate)
    {
        var connected = IsLogicallyConnected(candidate);
        var canUseV1 = connected && IsV1Geometry(candidate);
        var schema = (candidate.SchemaVersion == 1 || candidate.SchemaVersion == 6 &&
            candidate.GeometryProfile == RectangleProfile) && canUseV1 ? 1
            : candidate.SchemaVersion >= 4 ? 4
            : candidate.SchemaVersion >= 3 ? 3
            : 2;
        var profile = schema == 1 ? RectangleProfile : SimplePolygonProfile;
        var state = connected ? DungeonDocumentState.Validated : DungeonDocumentState.Draft;
        return OperationResult<DungeonDocument>.Ok(candidate.WithEditingState(candidate.Rooms, candidate.EntryRoomId, candidate.ExitRoomId,
            candidate.Connections, candidate.Corridors, candidate.Doors, schema, profile, state));
    }

    private static OperationResult<DungeonDocument> Validate(DungeonDocument candidate)
    {
        var diagnostics = candidate.SchemaVersion == 6 && candidate.DocumentState == DungeonDocumentState.Draft
            ? DungeonValidator.ValidateForAuthoring(candidate) : DungeonValidator.Validate(candidate);
        return diagnostics.Count == 0 ? OperationResult<DungeonDocument>.Ok(candidate) : OperationResult<DungeonDocument>.Fail(diagnostics);
    }

    private static OperationResult<PolygonCm> Normalize(PolygonCm polygon)
    {
        try { return OperationResult<PolygonCm>.Ok(PolygonGeometry.Normalize(polygon.Vertices)); }
        catch (Exception exception) when (exception is ArgumentException or OverflowException)
        {
            return OperationResult<PolygonCm>.Fail(new Diagnostic("geometry.invalid", "polygon", exception.Message));
        }
    }

    private static bool IsV1Geometry(DungeonDocument document) =>
        document.Rooms.All(room => IsV1Rectangle(room.Polygon))
        && document.Corridors.All(corridor => IsV1Rectangle(corridor.Polygon))
        && document.Doors.All(door => door.A.X == door.B.X || door.A.Y == door.B.Y);

    private static bool IsV1Rectangle(PolygonCm polygon)
    {
        if (polygon.Vertices.Count != 4 || !PolygonGeometry.IsCanonical(polygon)) return false;
        var minX = polygon.Vertices.Min(point => point.X); var minY = polygon.Vertices.Min(point => point.Y);
        var maxX = polygon.Vertices.Max(point => point.X); var maxY = polygon.Vertices.Max(point => point.Y);
        return minX < maxX && minY < maxY && polygon.Vertices.SequenceEqual(new[]
        {
            new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
        });
    }

    private static bool IsLogicallyConnected(DungeonDocument document)
    {
        if (document.Rooms.Count == 0) return false;
        var adjacency = document.Rooms.ToDictionary(room => room.Id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var connection in document.Connections)
        {
            if (!adjacency.TryGetValue(connection.FromRoomId, out var from) || !adjacency.TryGetValue(connection.ToRoomId, out var to)) continue;
            from.Add(connection.ToRoomId);
            to.Add(connection.FromRoomId);
        }
        if (!adjacency.ContainsKey(document.EntryRoomId)) return false;
        var reached = new HashSet<string>(StringComparer.Ordinal) { document.EntryRoomId };
        var queue = new Queue<string>(); queue.Enqueue(document.EntryRoomId);
        while (queue.Count > 0)
            foreach (var next in adjacency[queue.Dequeue()])
                if (reached.Add(next)) queue.Enqueue(next);
        return reached.Count == document.Rooms.Count && reached.Contains(document.ExitRoomId);
    }

    private static (PointCm A, PointCm B) Ordered(PointCm a, PointCm b) => a.CompareTo(b) <= 0 ? (a, b) : (b, a);
    private static (string Low, string High) Pair(string left, string right) =>
        string.CompareOrdinal(left, right) <= 0 ? (left, right) : (right, left);

    private static OperationResult<DungeonDocument> Failure(string code, string path, string message) =>
        OperationResult<DungeonDocument>.Fail(new Diagnostic(code, path, message));
}
