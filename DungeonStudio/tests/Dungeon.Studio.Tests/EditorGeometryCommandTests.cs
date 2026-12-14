using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Unit")]
public sealed class EditorGeometryCommandTests
{
    private readonly ProjectJsonCodec _codec = new();

    [Test]
    public void CreateRoom_ProducesDraftAndUndoRedoRestoresCanonicalStateAndIdentity()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        session.MarkSaved(document);
        var command = new CreateRoomCommand("room-manual-1", Rectangle(4_000, 0, 500, 500), "Manual room");

        var created = session.Apply(session.Snapshot.Revision, command);

        Assert.That(created.Success, Is.True, Diagnostics(created.Diagnostics));
        Assert.That(created.Value!.IsDirty, Is.True);
        Assert.That(created.Value.Document!.SchemaVersion, Is.EqualTo(2));
        Assert.That(created.Value.Document.GeometryProfile, Is.EqualTo("simple-polygon-single-floor/v1"));
        Assert.That(created.Value.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(created.Value.Document.Rooms.Single(room => room.Id == command.RoomId).DisplayLabel, Is.EqualTo("Manual room"));
        var draftBytes = _codec.WriteCanonical(created.Value.Document);
        var loaded = _codec.ReadAndValidate(draftBytes);
        Assert.That(loaded.Success, Is.True, Diagnostics(loaded.Diagnostics));
        Assert.That(_codec.WriteCanonical(loaded.Value!), Is.EqualTo(draftBytes));

        var undone = session.Undo(created.Value.Revision);
        Assert.That(undone.Success, Is.True);
        Assert.That(undone.Value!.IsDirty, Is.False);
        Assert.That(_codec.WriteCanonical(undone.Value.Document!), Is.EqualTo(_codec.WriteCanonical(document)));

        var redone = session.Redo(undone.Value.Revision);
        Assert.That(redone.Success, Is.True);
        Assert.That(_codec.WriteCanonical(redone.Value!.Document!), Is.EqualTo(draftBytes));
        Assert.That(redone.Value.Document!.Rooms.Single(room => room.Id == command.RoomId).Id, Is.EqualTo(command.RoomId));
    }

    [Test]
    public void BlankManualProject_AllowsZeroRoomsAndExplicitAtomicRoleAssignment()
    {
        var blank = new StudioProjectService(_codec).CreateBlank();
        Assert.That(blank.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(blank.Rooms, Is.Empty);
        Assert.That(blank.EntryRoomId, Is.Empty);
        Assert.That(blank.ExitRoomId, Is.Empty);
        Assert.That(DungeonValidator.Validate(blank), Is.Empty);
        var session = NewSession(blank);

        var first = session.Apply(session.Snapshot.Revision,
            new CreateRoomCommand("manual-room-a", Rectangle(0, 0, 500, 500), "First room"));
        Assert.That(first.Success, Is.True, Diagnostics(first.Diagnostics));
        var firstEntrance = session.Apply(first.Value!.Revision,
            new SetRoomRoleCommand("manual-room-a", RoomRole.Entrance));
        Assert.That(firstEntrance.Success, Is.True, Diagnostics(firstEntrance.Diagnostics));
        var second = session.Apply(firstEntrance.Value!.Revision,
            new CreateRoomCommand("manual-room-b", Rectangle(1_000, 0, 500, 500), "Second room"));
        Assert.That(second.Success, Is.True, Diagnostics(second.Diagnostics));
        var secondExit = session.Apply(second.Value!.Revision,
            new SetRoomRoleCommand("manual-room-b", RoomRole.Exit));
        Assert.That(secondExit.Success, Is.True, Diagnostics(secondExit.Diagnostics));
        Assert.That(secondExit.Value!.Document!.EntryRoomId, Is.EqualTo("manual-room-a"));
        Assert.That(secondExit.Value.Document.ExitRoomId, Is.EqualTo("manual-room-b"));
        Assert.That(secondExit.Value.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(DungeonValidator.Validate(secondExit.Value.Document), Is.Empty);

        var manualConnection = new CreateConnectionCommand("manual-room-a", "manual-room-b", "manual-connection",
            "manual-corridor", "manual-door-a", "manual-door-b");
        var connected = session.Apply(secondExit.Value.Revision, manualConnection);
        Assert.That(connected.Success, Is.True, Diagnostics(connected.Diagnostics));
        Assert.That(connected.Value!.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Validated));
        Assert.That(connected.Value.Document.PackLock, Is.Empty, "Manual documents have no synthetic content-pack lock.");
        Assert.That(DungeonValidator.Validate(connected.Value.Document), Is.Empty);
        var manualBytes = _codec.WriteCanonical(connected.Value.Document);
        Assert.That(_codec.ReadAndValidate(manualBytes).Success, Is.True);
        var connectionUndo = session.Undo(connected.Value.Revision);
        Assert.That(connectionUndo.Value!.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var connectionRedo = session.Redo(connectionUndo.Value.Revision);
        Assert.That(_codec.WriteCanonical(connectionRedo.Value!.Document!), Is.EqualTo(manualBytes));

        var changedEntry = session.Apply(session.Snapshot.Revision,
            new SetRoomRoleCommand("manual-room-b", RoomRole.Entrance));
        Assert.That(changedEntry.Success, Is.True, Diagnostics(changedEntry.Diagnostics));
        Assert.That(changedEntry.Value!.Document!.EntryRoomId, Is.EqualTo("manual-room-b"));
        Assert.That(changedEntry.Value.Document.Rooms.Single(room => room.Id == "manual-room-a").Role, Is.EqualTo(RoomRole.Room));
        var undo = session.Undo(changedEntry.Value.Revision);
        Assert.That(undo.Value!.Document!.EntryRoomId, Is.EqualTo("manual-room-a"));
        Assert.That(undo.Value.Document.Rooms.Single(room => room.Id == "manual-room-a").Role, Is.EqualTo(RoomRole.Entrance));
        var redo = session.Redo(undo.Value.Revision);
        Assert.That(redo.Value!.Document!.EntryRoomId, Is.EqualTo("manual-room-b"));
        Assert.That(DungeonValidator.Validate(redo.Value.Document!), Is.Empty);

        var emptySession = NewSession(blank);
        var onlyRoom = emptySession.Apply(emptySession.Snapshot.Revision,
            new CreateRoomCommand("manual-room-only", Rectangle(0, 0, 500, 500)));
        Assert.That(onlyRoom.Success, Is.True, Diagnostics(onlyRoom.Diagnostics));
        var removed = emptySession.Apply(onlyRoom.Value!.Revision, new DeleteRoomCommand("manual-room-only"));
        Assert.That(removed.Success, Is.True, Diagnostics(removed.Diagnostics));
        Assert.That(removed.Value!.Document!.Rooms, Is.Empty);
        Assert.That(removed.Value.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(DungeonValidator.Validate(removed.Value.Document), Is.Empty);
        var emptyUndo = emptySession.Undo(removed.Value.Revision);
        Assert.That(emptyUndo.Value!.Document!.Rooms.Single().Id, Is.EqualTo("manual-room-only"));
    }

    [Test]
    public void MoveAndResizeConnectedRoom_ReroutePortalsAndPreserveAllSurvivingIds()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        var originalConnection = document.Connections.Single();
        var originalCorridor = document.Corridors.Single();
        var originalDoors = document.Doors.OrderBy(door => door.Id, StringComparer.Ordinal).Select(door => door.Id).ToArray();

        var moved = session.Apply(session.Snapshot.Revision, new MoveRoomCommand("room-1", -1_000, 0));

        Assert.That(moved.Success, Is.True, Diagnostics(moved.Diagnostics));
        Assert.That(moved.Value!.Document!.Rooms.Single(room => room.Id == "room-1").Id, Is.EqualTo("room-1"));
        Assert.That(moved.Value.Document.Connections.Single().Id, Is.EqualTo(originalConnection.Id));
        Assert.That(moved.Value.Document.Corridors.Single().Id, Is.EqualTo(originalCorridor.Id));
        Assert.That(moved.Value.Document.Doors.Select(door => door.Id).OrderBy(id => id, StringComparer.Ordinal), Is.EqualTo(originalDoors));
        Assert.That(DungeonValidator.Validate(moved.Value.Document), Is.Empty);

        var resized = session.Apply(moved.Value.Revision,
            new ResizeRoomCommand("room-1", Rectangle(-1_000, 0, 600, 500)));
        Assert.That(resized.Success, Is.True, Diagnostics(resized.Diagnostics));
        Assert.That(resized.Value!.Document!.Rooms.Single(room => room.Id == "room-1").Polygon.Vertices.Max(point => point.X), Is.EqualTo(-400));
        Assert.That(resized.Value.Document.Connections.Single().Id, Is.EqualTo(originalConnection.Id));
        Assert.That(resized.Value.Document.Corridors.Single().Id, Is.EqualTo(originalCorridor.Id));
        Assert.That(DungeonValidator.Validate(resized.Value.Document), Is.Empty);
    }

    [Test]
    public void EditPolygonVertices_ChangesOnlyTargetGeometryAndUndoRestoresExactV1Bytes()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        var added = session.Apply(session.Snapshot.Revision,
            new CreateRoomCommand("room-manual-vertex", Rectangle(4_000, 0, 500, 500), "Vertex room"));
        Assert.That(added.Success, Is.True, Diagnostics(added.Diagnostics));
        var beforeVertexEdit = _codec.WriteCanonical(added.Value!.Document!);
        var triangle = PolygonGeometry.Normalize(new[]
        {
            new PointCm(4_000, 0), new PointCm(4_500, 0), new PointCm(4_250, 500)
        });

        var edited = session.Apply(added.Value.Revision, new EditRoomVerticesCommand("room-manual-vertex", triangle));

        Assert.That(edited.Success, Is.True, Diagnostics(edited.Diagnostics));
        Assert.That(edited.Value!.Document!.Rooms.Single(room => room.Id == "room-manual-vertex").Polygon.Vertices.Count, Is.EqualTo(3));
        Assert.That(edited.Value.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var undo = session.Undo(edited.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(beforeVertexEdit));
        Assert.That(undo.Value.IsDirty, Is.True);
    }

    [Test]
    public void EditPassageGeometry_PreservesConnectionCorridorAndDoorIdentities_AndRoundTrips()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        var originalConnection = document.Connections.Single();
        var originalCorridor = document.Corridors.Single();
        var originalDoors = document.Doors.ToDictionary(door => door.RoomId, door => door.Id, StringComparer.Ordinal);
        var customCorridor = Rectangle(500, 100, 500, 300);
        var doors = new[]
        {
            new DoorSegmentGeometry("room-1", new PointCm(500, 100), new PointCm(500, 400)),
            new DoorSegmentGeometry("room-2", new PointCm(1_000, 100), new PointCm(1_000, 400))
        };

        var edited = session.Apply(session.Snapshot.Revision,
            new EditConnectionGeometryCommand(originalConnection.Id, customCorridor, doors));

        Assert.That(edited.Success, Is.True, Diagnostics(edited.Diagnostics));
        Assert.That(edited.Value!.Document!.Connections.Single().Id, Is.EqualTo(originalConnection.Id));
        Assert.That(edited.Value.Document.Corridors.Single().Id, Is.EqualTo(originalCorridor.Id));
        Assert.That(edited.Value.Document.Doors.ToDictionary(door => door.RoomId, door => door.Id), Is.EqualTo(originalDoors));
        Assert.That(DungeonValidator.Validate(edited.Value.Document), Is.Empty);
        var bytes = _codec.WriteCanonical(edited.Value.Document);
        var reopened = _codec.ReadAndValidate(bytes);
        Assert.That(reopened.Success, Is.True, Diagnostics(reopened.Diagnostics));
        Assert.That(_codec.WriteCanonical(reopened.Value!), Is.EqualTo(bytes));

        var undone = session.Undo(edited.Value.Revision);
        Assert.That(_codec.WriteCanonical(undone.Value!.Document!), Is.EqualTo(_codec.WriteCanonical(document)));
        var redone = session.Redo(undone.Value.Revision);
        Assert.That(_codec.WriteCanonical(redone.Value!.Document!), Is.EqualTo(bytes));
    }

    [Test]
    public void MoveDoorHandle_UpdatesDoorAndCorridorAtomicallyAndUndoRedoPreservesIds()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        var connection = document.Connections.Single();
        var corridor = document.Corridors.Single();
        var door = document.Doors.Single(item => item.RoomId == "room-1");
        var before = _codec.WriteCanonical(document);

        var wrongAxis = session.Apply(session.Snapshot.Revision,
            new MoveDoorCommand(connection.Id, door.Id, 50, 0));
        Assert.That(wrongAxis.Success, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
        Assert.That(session.Snapshot.CanUndo, Is.False);

        var moved = session.Apply(session.Snapshot.Revision,
            new MoveDoorCommand(connection.Id, door.Id, 0, 50));
        Assert.That(moved.Success, Is.True, Diagnostics(moved.Diagnostics));
        var updatedDoor = moved.Value!.Document!.Doors.Single(item => item.Id == door.Id);
        var updatedCorridor = moved.Value.Document.Corridors.Single(item => item.Id == corridor.Id);
        Assert.That(updatedDoor.A, Is.EqualTo(new PointCm(500, 200)));
        Assert.That(updatedDoor.B, Is.EqualTo(new PointCm(500, 400)));
        Assert.That(updatedCorridor.Polygon.Vertices, Does.Contain(new PointCm(500, 200)));
        Assert.That(updatedCorridor.Polygon.Vertices, Does.Contain(new PointCm(500, 400)));
        Assert.That(moved.Value.Document.Connections.Single().Id, Is.EqualTo(connection.Id));
        Assert.That(moved.Value.Document.Corridors.Single().Id, Is.EqualTo(corridor.Id));
        Assert.That(moved.Value.Document.Doors.Select(item => item.Id).OrderBy(id => id, StringComparer.Ordinal),
            Is.EqualTo(document.Doors.Select(item => item.Id).OrderBy(id => id, StringComparer.Ordinal)));
        Assert.That(moved.Value.Document.SchemaVersion, Is.EqualTo(3),
            "Geometry edits use the route-aware schema that preserves fixed corridor paths.");
        Assert.That(DungeonValidator.Validate(moved.Value.Document), Is.Empty);
        var movedBytes = _codec.WriteCanonical(moved.Value.Document);

        var undo = session.Undo(moved.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(before));
        var redo = session.Redo(undo.Value.Revision);
        Assert.That(_codec.WriteCanonical(redo.Value!.Document!), Is.EqualTo(movedBytes));
    }

    [Test]
    public void RelocatePortalToAnotherPolygonWall_ReroutesAtomicallyAndPreservesIdentity()
    {
        var rectangleDocument = ConnectedDocument(2);
        var roomA = rectangleDocument.Rooms.Single(room => room.Id == "room-1");
        var lShapedRoom = roomA.WithPolygon(new PolygonCm(new[]
        {
            new PointCm(0, 0), new PointCm(500, 0), new PointCm(500, 500),
            new PointCm(250, 500), new PointCm(250, 250), new PointCm(0, 250)
        }));
        var sourceCorridor = rectangleDocument.Corridors.Single();
        var automaticCorridor = sourceCorridor.WithGeometry(sourceCorridor.Polygon, CorridorRoute.Automatic());
        var document = rectangleDocument.WithEditingState(
            rectangleDocument.Rooms.Select(room => room.Id == roomA.Id ? lShapedRoom : room),
            rectangleDocument.EntryRoomId, rectangleDocument.ExitRoomId,
            rectangleDocument.Connections,
            rectangleDocument.Corridors.Select(item => item.Id == automaticCorridor.Id ? automaticCorridor : item),
            rectangleDocument.Doors,
            2, "simple-polygon-single-floor/v1", rectangleDocument.DocumentState);
        Assert.That(DungeonValidator.Validate(document), Is.Empty, Diagnostics(DungeonValidator.Validate(document)));

        var session = NewSession(document);
        var connection = document.Connections.Single();
        var corridor = document.Corridors.Single();
        var movingDoor = document.Doors.Single(door => door.RoomId == roomA.Id);
        var oppositeDoor = document.Doors.Single(door => door.Id != movingDoor.Id);
        var before = _codec.WriteCanonical(document);
        var target = new PointCm(375, 500);

        var relocated = session.Apply(session.Snapshot.Revision,
            new RelocatePortalCommand(connection.Id, movingDoor.Id, target));

        Assert.That(relocated.Success, Is.True, Diagnostics(relocated.Diagnostics));
        var updated = relocated.Value!.Document!;
        Assert.That(updated.SchemaVersion, Is.EqualTo(3),
            "Relocation adds route metadata and upgrades legacy schema 2 to the route-aware schema.");
        var updatedDoor = updated.Doors.Single(door => door.Id == movingDoor.Id);
        var unchangedOppositeDoor = updated.Doors.Single(door => door.Id == oppositeDoor.Id);
        Assert.That(updatedDoor.A, Is.EqualTo(new PointCm(275, 500)));
        Assert.That(updatedDoor.B, Is.EqualTo(new PointCm(475, 500)));
        Assert.That(unchangedOppositeDoor.A, Is.EqualTo(oppositeDoor.A));
        Assert.That(unchangedOppositeDoor.B, Is.EqualTo(oppositeDoor.B));
        Assert.That(updated.Connections.Single().Id, Is.EqualTo(connection.Id));
        Assert.That(updated.Corridors.Single().Id, Is.EqualTo(corridor.Id));
        Assert.That(updated.Doors.Select(door => door.Id), Is.EquivalentTo(document.Doors.Select(door => door.Id)));
        Assert.That(updated.Corridors.Single().Polygon.Vertices, Is.Not.EqualTo(corridor.Polygon.Vertices));
        Assert.That(updated.Corridors.Single().Route.Mode, Is.EqualTo(CorridorRouteMode.Automatic));
        Assert.That(DungeonValidator.Validate(updated), Is.Empty, Diagnostics(DungeonValidator.Validate(updated)));

        var after = _codec.WriteCanonical(updated);
        var reopened = _codec.ReadAndValidate(after);
        Assert.That(reopened.Success, Is.True, Diagnostics(reopened.Diagnostics));
        Assert.That(_codec.WriteCanonical(reopened.Value!), Is.EqualTo(after));
        var reopenedCorridor = reopened.Value!.Corridors.Single(item => item.Id == corridor.Id);
        Assert.That(reopenedCorridor.Route.Mode, Is.EqualTo(CorridorRouteMode.Automatic));
        Assert.That(reopenedCorridor.Polygon.Vertices, Is.EqualTo(updated.Corridors.Single().Polygon.Vertices));
        var undone = session.Undo(relocated.Value.Revision);
        Assert.That(_codec.WriteCanonical(undone.Value!.Document!), Is.EqualTo(before));
        var redone = session.Redo(undone.Value.Revision);
        Assert.That(_codec.WriteCanonical(redone.Value!.Document!), Is.EqualTo(after));
    }

    [Test]
    public void RelocatePortalAfterManualRouteEditPreservesTheExistingRouteSuffix()
    {
        var document = ConnectedDocument(2);
        var connection = document.Connections.Single();
        var corridor = document.Corridors.Single();
        var originalBends = new[]
        {
            new PointCm(650, 250), new PointCm(650, -300),
            new PointCm(898, -300), new PointCm(898, 250)
        };
        var session = NewSession(document);
        var routeEdit = session.Apply(session.Snapshot.Revision,
            new SetCorridorRouteCommand(connection.Id, originalBends));
        Assert.That(routeEdit.Success, Is.True, Diagnostics(routeEdit.Diagnostics));
        var authoredDocument = routeEdit.Value!.Document!;
        var before = _codec.WriteCanonical(authoredDocument);
        var movingDoor = authoredDocument.Doors.Single(door => door.RoomId == "room-1");
        var oppositeDoor = authoredDocument.Doors.Single(door => door.Id != movingDoor.Id);

        var relocated = session.Apply(routeEdit.Value.Revision,
            new RelocatePortalCommand(connection.Id, movingDoor.Id, new PointCm(250, 500)));

        Assert.That(relocated.Success, Is.True, Diagnostics(relocated.Diagnostics));
        var updated = relocated.Value!.Document!;
        var updatedCorridor = updated.Corridors.Single(item => item.Id == corridor.Id);
        Assert.That(updatedCorridor.Route.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(updatedCorridor.Route.Bends.Count, Is.GreaterThan(originalBends.Length));
        Assert.That(updatedCorridor.Route.Bends.TakeLast(originalBends.Length), Is.EqualTo(originalBends),
            "Local endpoint adaptation must retain every original bend and its order.");
        Assert.That(updated.Doors.Single(item => item.Id == oppositeDoor.Id).A, Is.EqualTo(oppositeDoor.A));
        Assert.That(updated.Doors.Single(item => item.Id == oppositeDoor.Id).B, Is.EqualTo(oppositeDoor.B));
        Assert.That(updated.Connections.Single().Id, Is.EqualTo(connection.Id));
        Assert.That(updated.Corridors.Single().Id, Is.EqualTo(corridor.Id));
        Assert.That(updated.Doors.Select(item => item.Id), Is.EquivalentTo(authoredDocument.Doors.Select(item => item.Id)));
        Assert.That(DungeonValidator.Validate(updated), Is.Empty, Diagnostics(DungeonValidator.Validate(updated)));

        var after = _codec.WriteCanonical(updated);
        var reopened = _codec.ReadAndValidate(after);
        Assert.That(reopened.Success, Is.True, Diagnostics(reopened.Diagnostics));
        var reopenedCorridor = reopened.Value!.Corridors.Single(item => item.Id == corridor.Id);
        Assert.That(reopenedCorridor.Route.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(reopenedCorridor.Route.Bends, Is.EqualTo(updatedCorridor.Route.Bends));
        Assert.That(_codec.WriteCanonical(reopened.Value!), Is.EqualTo(after));

        var undone = session.Undo(relocated.Value.Revision);
        Assert.That(_codec.WriteCanonical(undone.Value!.Document!), Is.EqualTo(before));
        var redone = session.Redo(undone.Value.Revision);
        Assert.That(_codec.WriteCanonical(redone.Value!.Document!), Is.EqualTo(after));
        var repeated = NewSession(authoredDocument);
        var repeatedResult = repeated.Apply(repeated.Snapshot.Revision,
            new RelocatePortalCommand(connection.Id, movingDoor.Id, new PointCm(250, 500)));
        Assert.That(repeatedResult.Success, Is.True, Diagnostics(repeatedResult.Diagnostics));
        Assert.That(_codec.WriteCanonical(repeatedResult.Value!.Document!), Is.EqualTo(after),
            "Local repair choices are deterministic across editor sessions.");
    }

    [Test]
    public void RelocatePortalAtToEndpointPreservesTheOriginalManualBendOrder()
    {
        var document = ConnectedDocument(2);
        var connection = document.Connections.Single();
        var originalBends = new[]
        {
            new PointCm(650, 250), new PointCm(650, -300),
            new PointCm(898, -300), new PointCm(898, 250)
        };
        var session = NewSession(document);
        var routeEdit = session.Apply(session.Snapshot.Revision,
            new SetCorridorRouteCommand(connection.Id, originalBends));
        Assert.That(routeEdit.Success, Is.True, Diagnostics(routeEdit.Diagnostics));
        var authored = routeEdit.Value!.Document!;
        var movingDoor = authored.Doors.Single(door => door.RoomId == connection.ToRoomId);
        var oppositeDoor = authored.Doors.Single(door => door.Id != movingDoor.Id);

        var relocated = session.Apply(routeEdit.Value.Revision,
            new RelocatePortalCommand(connection.Id, movingDoor.Id, new PointCm(1_250, 500)));

        Assert.That(relocated.Success, Is.True, Diagnostics(relocated.Diagnostics));
        var updated = relocated.Value!.Document!;
        var updatedRoute = updated.Corridors.Single(item => item.ConnectionId == connection.Id).Route;
        Assert.That(updatedRoute.Mode, Is.EqualTo(CorridorRouteMode.Manual));
        Assert.That(updatedRoute.Bends.Take(originalBends.Length), Is.EqualTo(originalBends),
            "Moving the To endpoint must preserve every authored bend and its order.");
        Assert.That(updated.Doors.Single(item => item.Id == oppositeDoor.Id).A, Is.EqualTo(oppositeDoor.A));
        Assert.That(updated.Doors.Single(item => item.Id == oppositeDoor.Id).B, Is.EqualTo(oppositeDoor.B));
        Assert.That(DungeonValidator.Validate(updated), Is.Empty, Diagnostics(DungeonValidator.Validate(updated)));
    }

    [Test]
    public void RelocatePortalWithIncompatibleZeroBendManualRouteIsRejectedWithoutMutation()
    {
        var document = ConnectedDocument(2);
        var connection = document.Connections.Single();
        var session = NewSession(document);
        var routeEdit = session.Apply(session.Snapshot.Revision,
            new SetCorridorRouteCommand(connection.Id, Array.Empty<PointCm>()));
        Assert.That(routeEdit.Success, Is.True, Diagnostics(routeEdit.Diagnostics));
        var authored = routeEdit.Value!.Document!;
        var before = _codec.WriteCanonical(authored);
        var revision = routeEdit.Value.Revision;
        var movingDoor = authored.Doors.Single(door => door.RoomId == "room-1");

        var rejected = session.Apply(revision,
            new RelocatePortalCommand(connection.Id, movingDoor.Id, new PointCm(250, 500)));

        Assert.That(rejected.Success, Is.False);
        Assert.That(rejected.Diagnostics.Select(item => item.Code), Does.Contain("route.manual-relocation"));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.CanUndo, Is.True);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
    }

    [Test]
    public void RelocatePortalToUnsupportedNearestWall_IsRejectedWithoutChangingSession()
    {
        var rectangleDocument = ConnectedDocument(2);
        var roomA = rectangleDocument.Rooms.Single(room => room.Id == "room-1");
        var chamferedRoom = roomA.WithPolygon(new PolygonCm(new[]
        {
            new PointCm(0, 0), new PointCm(500, 0), new PointCm(500, 500),
            new PointCm(200, 500), new PointCm(0, 300)
        }));
        var document = rectangleDocument.WithEditingState(
            rectangleDocument.Rooms.Select(room => room.Id == roomA.Id ? chamferedRoom : room),
            rectangleDocument.EntryRoomId, rectangleDocument.ExitRoomId,
            rectangleDocument.Connections, rectangleDocument.Corridors, rectangleDocument.Doors,
            3, "simple-polygon-single-floor/v1", rectangleDocument.DocumentState);
        Assert.That(DungeonValidator.Validate(document), Is.Empty, Diagnostics(DungeonValidator.Validate(document)));
        var session = NewSession(document);
        var connection = document.Connections.Single();
        var door = document.Doors.Single(item => item.RoomId == roomA.Id);
        var before = _codec.WriteCanonical(document);
        var revision = session.Snapshot.Revision;

        var rejected = session.Apply(revision,
            new RelocatePortalCommand(connection.Id, door.Id, new PointCm(100, 400)));

        Assert.That(rejected.Success, Is.False);
        Assert.That(rejected.Diagnostics.Select(item => item.Code), Does.Contain("portal.wall-unavailable"));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.CanUndo, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
    }

    [Test]
    public void InvalidOverlapAndStaleCommands_LeaveRevisionHistoryDirtyStateAndBytesUnchanged()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        session.MarkSaved(document);
        var before = _codec.WriteCanonical(document);
        var revision = session.Snapshot.Revision;

        var invalid = session.Apply(revision, new CreateRoomCommand("room-overlap", Rectangle(250, 0, 500, 500), "Overlap"));
        Assert.That(invalid.Success, Is.False);
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(session.Snapshot.CanUndo, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));

        var stale = session.Apply(revision - 1, new MoveRoomCommand("room-1", 10, 0));
        Assert.That(stale.Success, Is.False);
        Assert.That(stale.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain("session.stale"));
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
    }

    [Test]
    public void DeleteProtectedRoom_RequiresExplicitReplacementAndCommitsCascadeAtomically()
    {
        var document = ConnectedDocument(3);
        var session = NewSession(document);
        session.MarkSaved(document);
        var before = _codec.WriteCanonical(document);
        var revision = session.Snapshot.Revision;

        var canceled = session.Apply(revision, new DeleteRoomCommand("room-1"));
        Assert.That(canceled.Success, Is.False);
        Assert.That(canceled.Diagnostics.Select(diagnostic => diagnostic.Code), Does.Contain("entry.replacement-required"));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));

        var deleted = session.Apply(revision, new DeleteRoomCommand("room-1", replacementEntryRoomId: "room-2"));
        Assert.That(deleted.Success, Is.True, Diagnostics(deleted.Diagnostics));
        Assert.That(deleted.Value!.IsDirty, Is.True);
        Assert.That(deleted.Value.Document!.Rooms.Select(room => room.Id), Is.EquivalentTo(new[] { "room-2", "room-3" }));
        Assert.That(deleted.Value.Document.EntryRoomId, Is.EqualTo("room-2"));
        Assert.That(deleted.Value.Document.ExitRoomId, Is.EqualTo("room-3"));
        Assert.That(deleted.Value.Document.Rooms.Single(room => room.Id == "room-2").Role, Is.EqualTo(RoomRole.Entrance));
        Assert.That(deleted.Value.Document.Connections.Select(connection => connection.Id), Is.EqualTo(new[] { "connection-2" }));
        Assert.That(deleted.Value.Document.Corridors.Select(corridor => corridor.Id), Is.EqualTo(new[] { "corridor-2" }));
        Assert.That(deleted.Value.Document.Doors.Select(door => door.CorridorId).Distinct(), Is.EqualTo(new[] { "corridor-2" }));

        var undone = session.Undo(deleted.Value.Revision);
        Assert.That(undone.Value!.IsDirty, Is.False);
        Assert.That(_codec.WriteCanonical(undone.Value.Document!), Is.EqualTo(before));
        var redone = session.Redo(undone.Value.Revision);
        Assert.That(_codec.WriteCanonical(redone.Value!.Document!), Is.EqualTo(_codec.WriteCanonical(deleted.Value.Document!)));
    }

    [Test]
    public void DeleteConnection_PersistsDraftAndUndoRestoresValidatedV1()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        session.MarkSaved(document);

        var disconnected = session.Apply(session.Snapshot.Revision, new DeleteConnectionCommand("connection-1"));

        Assert.That(disconnected.Success, Is.True, Diagnostics(disconnected.Diagnostics));
        Assert.That(disconnected.Value!.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(disconnected.Value.Document.SchemaVersion, Is.EqualTo(2));
        Assert.That(disconnected.Value.Document.Connections, Is.Empty);
        Assert.That(disconnected.Value.Document.Corridors, Is.Empty);
        Assert.That(disconnected.Value.Document.Doors, Is.Empty);
        Assert.That(_codec.ReadAndValidate(_codec.WriteCanonical(disconnected.Value.Document)).Success, Is.True);

        var undone = session.Undo(disconnected.Value.Revision);
        Assert.That(undone.Value!.Document!.SchemaVersion, Is.EqualTo(1));
        Assert.That(undone.Value.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Validated));
        Assert.That(_codec.WriteCanonical(undone.Value.Document), Is.EqualTo(_codec.WriteCanonical(document)));
        Assert.That(undone.Value.IsDirty, Is.False);
    }

    [Test]
    public void DeleteConnection_UnknownIdentityReturnsDiagnosticWithoutMutation()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        var before = _codec.WriteCanonical(document);
        var revision = session.Snapshot.Revision;

        var rejected = session.Apply(revision, new DeleteConnectionCommand("connection-missing"));

        Assert.That(rejected.Success, Is.False);
        Assert.That(rejected.Diagnostics.Select(item => item.Code), Does.Contain("connection.missing"));
        Assert.That(rejected.Diagnostics.Single().Message, Does.Contain("no longer exists"));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.CanUndo, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
    }

    [Test]
    public void CreateConnection_FromValidDraftRestoresConnectivityWithFreshStableIds()
    {
        var document = ConnectedDocument(3);
        var session = NewSession(document);
        var disconnected = session.Apply(session.Snapshot.Revision, new DeleteConnectionCommand("connection-1"));
        Assert.That(disconnected.Success, Is.True, Diagnostics(disconnected.Diagnostics));
        Assert.That(disconnected.Value!.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var draftBytes = _codec.WriteCanonical(disconnected.Value.Document);
        var command = new CreateConnectionCommand("room-1", "room-2", "connection-manual", "corridor-manual",
            "door-manual-a", "door-manual-b");

        var connected = session.Apply(disconnected.Value.Revision, command);

        Assert.That(connected.Success, Is.True, Diagnostics(connected.Diagnostics));
        Assert.That(connected.Value!.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Validated));
        Assert.That(connected.Value.Document.SchemaVersion, Is.EqualTo(2));
        Assert.That(connected.Value.Document.Connections.Single(item => item.Id == command.ConnectionId).Id, Is.EqualTo(command.ConnectionId));
        Assert.That(connected.Value.Document.Corridors.Single(item => item.Id == command.CorridorId).Id, Is.EqualTo(command.CorridorId));
        Assert.That(connected.Value.Document.Doors.Select(item => item.Id), Does.Contain(command.DoorAId).And.Contain(command.DoorBId));
        Assert.That(DungeonValidator.Validate(connected.Value.Document), Is.Empty);
        var connectedBytes = _codec.WriteCanonical(connected.Value.Document);

        var undo = session.Undo(connected.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(draftBytes));
        Assert.That(undo.Value.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var redo = session.Redo(undo.Value.Revision);
        Assert.That(_codec.WriteCanonical(redo.Value!.Document!), Is.EqualTo(connectedBytes));
    }

    [Test]
    public void CreateConnection_TriesDeterministicAlternatePortalWhenCenteredRouteCrossesRoom()
    {
        var document = PassageWithCenterBlocked();
        Assert.That(DungeonValidator.Validate(document), Is.Empty);
        var first = NewSession(document);
        var second = NewSession(document);
        var command = new CreateConnectionCommand("route-a", "route-b", "connection-route", "corridor-route",
            "door-route-a", "door-route-b");
        var before = _codec.WriteCanonical(document);

        var roomA = document.Rooms.Single(room => room.Id == command.RoomAId);
        var roomB = document.Rooms.Single(room => room.Id == command.RoomBId);
        var blockedCenter = DirectPassageRouter.FindCandidates(roomA, roomB).First();
        var centeredConnection = new ConnectionModel(command.ConnectionId, command.RoomAId, command.RoomBId);
        var centeredCorridor = new CorridorModel(command.CorridorId, command.ConnectionId, roomA.FloorId, blockedCenter.CorridorPolygon);
        static (PointCm A, PointCm B) Ordered(PointCm a, PointCm b) => a.CompareTo(b) <= 0 ? (a, b) : (b, a);
        var centeredDoorA = Ordered(blockedCenter.RoomADoorA, blockedCenter.RoomADoorB);
        var centeredDoorB = Ordered(blockedCenter.RoomBDoorA, blockedCenter.RoomBDoorB);
        var centered = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            new[] { centeredConnection }, new[] { centeredCorridor }, new[]
            {
                new DoorModel(command.DoorAId, roomA.Id, centeredCorridor.Id, roomA.FloorId, centeredDoorA.A, centeredDoorA.B, "studio.test/door"),
                new DoorModel(command.DoorBId, roomB.Id, centeredCorridor.Id, roomB.FloorId, centeredDoorB.A, centeredDoorB.B, "studio.test/door")
            }, 2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        Assert.That(DungeonValidator.Validate(centered).Select(item => item.Code), Does.Contain("geometry.false-contact"),
            "The centered route reproduces the reported blocker contact; routing must find a valid alternative without weakening validation.");

        var connected = first.Apply(first.Snapshot.Revision, command);
        var repeated = second.Apply(second.Snapshot.Revision, command);

        Assert.That(connected.Success, Is.True, Diagnostics(connected.Diagnostics));
        Assert.That(repeated.Success, Is.True, Diagnostics(repeated.Diagnostics));
        var resultDocument = connected.Value!.Document!;
        Assert.That(_codec.WriteCanonical(repeated.Value!.Document!), Is.EqualTo(_codec.WriteCanonical(resultDocument)),
            "The route choice must be deterministic for the same room geometry.");
        var corridor = resultDocument.Corridors.Single(item => item.Id == command.CorridorId);
        Assert.That(corridor.Polygon.Vertices.Min(point => point.Y), Is.GreaterThan(250),
            "The centered portal crosses the blocker; a valid alternate must clear it.");
        Assert.That(resultDocument.Doors.Select(item => item.Id), Does.Contain(command.DoorAId).And.Contain(command.DoorBId));
        Assert.That(DungeonValidator.Validate(resultDocument), Is.Empty);

        var bytes = _codec.WriteCanonical(resultDocument);
        var undo = first.Undo(connected.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(before));
        var redo = first.Redo(undo.Value.Revision);
        Assert.That(_codec.WriteCanonical(redo.Value!.Document!), Is.EqualTo(bytes));
    }

    [Test]
    public void CreateConnection_RoutesAroundRoomBlockerWithDeterministicOrthogonalGeometry()
    {
        var document = ManualDraft(
            TestRoom("route-a", Rectangle(0, 0, 500, 500), RoomRole.Entrance, "Entrance"),
            TestRoom("route-b", Rectangle(1_500, 1_000, 500, 500), RoomRole.Exit, "Exit"),
            TestRoom("route-blocker", Rectangle(700, 250, 500, 500), RoomRole.Room, "Blocking room"));
        Assert.That(DungeonValidator.Validate(document), Is.Empty);
        var roomA = document.Rooms.Single(room => room.Id == "route-a");
        var roomB = document.Rooms.Single(room => room.Id == "route-b");
        Assert.That(DirectPassageRouter.FindCandidates(roomA, roomB), Is.Empty,
            "The fixture requires a bend because there is no shared wall-axis projection.");
        var session = NewSession(document);
        session.MarkSaved(document);
        var before = _codec.WriteCanonical(document);
        var command = new CreateConnectionCommand("route-a", "route-b", "route-connection", "route-corridor",
            "route-door-a", "route-door-b");

        var connected = session.Apply(session.Snapshot.Revision, command);
        var repeatedSession = NewSession(document);
        var repeated = repeatedSession.Apply(repeatedSession.Snapshot.Revision, command);

        Assert.That(connected.Success, Is.True, Diagnostics(connected.Diagnostics));
        Assert.That(repeated.Success, Is.True, Diagnostics(repeated.Diagnostics));
        var resultDocument = connected.Value!.Document!;
        var corridor = resultDocument.Corridors.Single(item => item.Id == command.CorridorId);
        Assert.That(corridor.Polygon.Vertices.Count, Is.GreaterThan(4), "The passage is an actual multi-segment orthogonal polygon.");
        Assert.That(PolygonGeometry.PolygonsTouchOrOverlap(corridor.Polygon,
            resultDocument.Rooms.Single(room => room.Id == "route-blocker").Polygon), Is.False);
        Assert.That(DungeonValidator.Validate(resultDocument), Is.Empty);
        var bytes = _codec.WriteCanonical(resultDocument);
        Assert.That(_codec.WriteCanonical(repeated.Value!.Document!), Is.EqualTo(bytes),
            "The orthogonal route must be deterministic across fresh editor sessions.");
        Assert.That(_codec.ReadAndValidate(bytes).Success, Is.True);

        var undo = session.Undo(connected.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(before));
        Assert.That(undo.Value.IsDirty, Is.False);
        var redo = session.Redo(undo.Value.Revision);
        Assert.That(_codec.WriteCanonical(redo.Value!.Document!), Is.EqualTo(bytes));
    }

    [Test]
    public void CreateConnection_WhenRoomAlreadyHasPassage_RoutesAroundItsExistingCorridor()
    {
        var roomA = TestRoom("route-a", Rectangle(0, 0, 500, 500), RoomRole.Entrance, "Entrance");
        var roomB = TestRoom("route-b", Rectangle(1_500, 0, 500, 500), RoomRole.Exit, "Exit");
        var roomC = TestRoom("route-c", Rectangle(1_000, 1_000, 500, 500), RoomRole.Room, "Existing neighbor");
        var blank = new StudioProjectService(_codec).CreateBlank();
        var draft = ManualDraft(blank, roomA, roomB, roomC);
        roomA = draft.Rooms.Single(room => room.Id == roomA.Id);
        roomB = draft.Rooms.Single(room => room.Id == roomB.Id);
        roomC = draft.Rooms.Single(room => room.Id == roomC.Id);
        var existingRoute = OrthogonalPassageRouter.FindCandidates(draft, roomA, roomC)
            .First(route => route.RoomADoorA == new PointCm(500, 150) && route.RoomADoorB == new PointCm(500, 350));
        var existing = AddConnection(draft, roomA, roomC, existingRoute, "existing-connection", "existing-corridor",
            "existing-door-a", "existing-door-c");
        Assert.That(DungeonValidator.Validate(existing), Is.Empty, "The source already has a valid physical connection.");

        var directRoutes = DirectPassageRouter.FindCandidates(roomA, roomB);
        Assert.That(directRoutes, Is.Not.Empty);
        var centeredDirect = directRoutes[0];
        var directCandidate = AddConnection(existing, roomA, roomB, centeredDirect, "test-connection", "test-corridor",
            "test-door-a", "test-door-b");
        Assert.That(DungeonValidator.Validate(directCandidate).Select(item => item.Code), Does.Contain("geometry.corridors-touch"),
            "The centered direct candidate must reproduce the existing-passage collision.");

        var session = NewSession(existing);
        session.MarkSaved(existing);
        var before = _codec.WriteCanonical(existing);
        var command = new CreateConnectionCommand("route-a", "route-b", "new-connection", "new-corridor",
            "new-door-a", "new-door-b");
        var connected = session.Apply(session.Snapshot.Revision, command);

        Assert.That(connected.Success, Is.True, Diagnostics(connected.Diagnostics));
        var result = connected.Value!.Document!;
        Assert.That(result.Connections.Select(item => item.Id), Is.EquivalentTo(new[] { "existing-connection", "new-connection" }));
        Assert.That(result.Corridors.Select(item => item.Id), Is.EquivalentTo(new[] { "existing-corridor", "new-corridor" }));
        Assert.That(result.Doors.Select(item => item.Id), Is.EquivalentTo(new[] { "existing-door-a", "existing-door-c", "new-door-a", "new-door-b" }));
        var newCorridor = result.Corridors.Single(item => item.Id == "new-corridor");
        Assert.That(PolygonGeometry.PolygonsTouchOrOverlap(newCorridor.Polygon,
            result.Corridors.Single(item => item.Id == "existing-corridor").Polygon), Is.False);
        Assert.That(DungeonValidator.Validate(result), Is.Empty);
        var bytes = _codec.WriteCanonical(result);
        Assert.That(_codec.ReadAndValidate(bytes).Success, Is.True);
        var undo = session.Undo(connected.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(before));
        var redo = session.Redo(undo.Value.Revision);
        Assert.That(_codec.WriteCanonical(redo.Value!.Document!), Is.EqualTo(bytes));
    }

    [Test]
    public void CreateConnection_AllowsPhysicallySeparateParallelPassagesAndTracksEachIdentity()
    {
        var roomA = TestRoom("parallel-room-a", Rectangle(0, 0, 1_000, 4_000), RoomRole.Entrance, "North Hall");
        var roomB = TestRoom("parallel-room-b", Rectangle(2_500, 0, 1_000, 4_000), RoomRole.Exit, "South Hall");
        var draft = ManualDraft(roomA, roomB);
        roomA = draft.Rooms.Single(room => room.Id == roomA.Id);
        roomB = draft.Rooms.Single(room => room.Id == roomB.Id);
        var session = NewSession(draft);
        session.MarkSaved(draft);

        var firstCommand = new CreateConnectionCommand(roomA.Id, roomB.Id,
            "parallel-connection-1", "parallel-corridor-1", "parallel-door-1a", "parallel-door-1b");
        var first = session.Apply(session.Snapshot.Revision, firstCommand);
        Assert.That(first.Success, Is.True, Diagnostics(first.Diagnostics));
        var firstDocument = first.Value!.Document!;
        var firstBytes = _codec.WriteCanonical(firstDocument);

        var secondCommand = new CreateConnectionCommand(roomA.Id, roomB.Id,
            "parallel-connection-2", "parallel-corridor-2", "parallel-door-2a", "parallel-door-2b");
        var second = session.Apply(first.Value.Revision, secondCommand);
        Assert.That(second.Success, Is.True, Diagnostics(second.Diagnostics));
        var document = second.Value!.Document!;
        Assert.That(document.Connections.Select(item => item.Id),
            Is.EquivalentTo(new[] { firstCommand.ConnectionId, secondCommand.ConnectionId }));
        Assert.That(document.Corridors.Select(item => item.ConnectionId),
            Is.EquivalentTo(new[] { firstCommand.ConnectionId, secondCommand.ConnectionId }));
        Assert.That(_codec.WriteCanonical(firstDocument), Is.EqualTo(firstBytes),
            "Adding a parallel passage does not mutate the existing passage snapshot.");
        Assert.That(document.Doors.Select(item => item.CorridorId).GroupBy(id => id).Select(group => group.Count()),
            Is.All.EqualTo(2));
        var firstCorridor = document.Corridors.Single(item => item.ConnectionId == firstCommand.ConnectionId);
        var secondCorridor = document.Corridors.Single(item => item.ConnectionId == secondCommand.ConnectionId);
        Assert.That(PolygonGeometry.PolygonsTouchOrOverlap(firstCorridor.Polygon, secondCorridor.Polygon), Is.False);
        Assert.That(DungeonValidator.Validate(document), Is.Empty);
        Assert.That(DungeonGraphTopology.CycleRank(document), Is.EqualTo(1),
            "Two distinct passages between two rooms contribute one cycle.");
        var schemaThree = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, document.Doors, 3,
            "simple-polygon-single-floor/v1", document.DocumentState);
        Assert.That(DungeonValidator.Validate(schemaThree), Is.Empty,
            "The authoring validator must compare logical and physical passage multiplicity.");

        var savedBytes = _codec.WriteCanonical(document);
        var reopened = _codec.ReadAndValidate(savedBytes);
        Assert.That(reopened.Success, Is.True, Diagnostics(reopened.Diagnostics));
        Assert.That(_codec.WriteCanonical(reopened.Value!), Is.EqualTo(savedBytes));
        Assert.That(reopened.Value!.Connections.Select(item => item.Id),
            Is.EquivalentTo(new[] { firstCommand.ConnectionId, secondCommand.ConnectionId }));

        var duplicateCorridor = new CorridorModel("parallel-corridor-overlap", "parallel-connection-overlap",
            firstCorridor.FloorId, firstCorridor.Polygon);
        var firstDoors = document.Doors.Where(door => door.CorridorId == firstCorridor.Id).ToArray();
        var overlapping = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections.Append(new ConnectionModel("parallel-connection-overlap", roomA.Id, roomB.Id)),
            document.Corridors.Append(duplicateCorridor),
            document.Doors.Append(new DoorModel("parallel-door-overlap-a", firstDoors[0].RoomId,
                duplicateCorridor.Id, firstDoors[0].FloorId, firstDoors[0].A, firstDoors[0].B, firstDoors[0].DoorDefinitionId))
                .Append(new DoorModel("parallel-door-overlap-b", firstDoors[1].RoomId,
                    duplicateCorridor.Id, firstDoors[1].FloorId, firstDoors[1].A, firstDoors[1].B, firstDoors[1].DoorDefinitionId)),
            document.SchemaVersion, document.GeometryProfile, document.DocumentState);
        Assert.That(DungeonValidator.Validate(overlapping).Select(item => item.Code),
            Does.Contain("geometry.corridors-touch"), "An overlapping duplicate physical route must be rejected by geometry validation.");
        var overlappingSchemaThree = overlapping.WithEditingState(overlapping.Rooms, overlapping.EntryRoomId,
            overlapping.ExitRoomId, overlapping.Connections, overlapping.Corridors, overlapping.Doors,
            3, "simple-polygon-single-floor/v1", overlapping.DocumentState);
        Assert.That(DungeonValidator.Validate(overlappingSchemaThree).Select(item => item.Code),
            Does.Contain("geometry.corridors-touch"),
            "The schema-v3 authoring validator must reject an overlapping parallel footprint too.");

        var deleted = session.Apply(second.Value.Revision, new DeleteConnectionCommand(firstCommand.ConnectionId));
        Assert.That(deleted.Success, Is.True, Diagnostics(deleted.Diagnostics));
        Assert.That(deleted.Value!.Document!.Connections.Select(item => item.Id), Is.EquivalentTo(new[] { secondCommand.ConnectionId }));
        Assert.That(deleted.Value.Document.Corridors.Select(item => item.ConnectionId), Is.EquivalentTo(new[] { secondCommand.ConnectionId }));
        Assert.That(deleted.Value.Document.Doors.All(door => door.CorridorId == secondCommand.CorridorId), Is.True);
        Assert.That(DungeonValidator.Validate(deleted.Value.Document), Is.Empty);
        var undo = session.Undo(deleted.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(savedBytes));
        var redo = session.Redo(undo.Value.Revision);
        Assert.That(_codec.WriteCanonical(redo.Value!.Document!), Is.EqualTo(_codec.WriteCanonical(deleted.Value.Document)));
    }

    [Test]
    public void CreateConnection_RejectsRoomsWithoutUsableOrthogonalDoorWallsWithoutMutation()
    {
        var a = new PolygonCm(new[] { new PointCm(0, 100), new PointCm(100, 0), new PointCm(200, 100), new PointCm(100, 200) });
        var b = new PolygonCm(new[] { new PointCm(2_000, 100), new PointCm(2_100, 0), new PointCm(2_200, 100), new PointCm(2_100, 200) });
        var document = ManualDraft(TestRoom("route-a", a, RoomRole.Entrance, "Entrance"),
            TestRoom("route-b", b, RoomRole.Exit, "Exit"));
        Assert.That(DungeonValidator.Validate(document), Is.Empty);
        var session = NewSession(document);
        session.MarkSaved(document);
        var before = _codec.WriteCanonical(document);
        var revision = session.Snapshot.Revision;

        var rejected = session.Apply(revision, new CreateConnectionCommand("route-a", "route-b", "impossible-connection",
            "impossible-corridor", "impossible-door-a", "impossible-door-b"));

        Assert.That(rejected.Success, Is.False);
        Assert.That(rejected.Diagnostics.Select(item => item.Code), Does.Contain("route.unavailable"));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(session.Snapshot.CanUndo, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
    }

    [Test]
    public void DeleteExit_RequiresAndAtomicallyAppliesExplicitReplacement()
    {
        var document = ConnectedDocument(3);
        var session = NewSession(document);
        var before = _codec.WriteCanonical(document);

        var deletedWithoutReplacement = session.Apply(session.Snapshot.Revision, new DeleteRoomCommand("room-3"));
        Assert.That(deletedWithoutReplacement.Success, Is.False);
        Assert.That(deletedWithoutReplacement.Diagnostics.Select(item => item.Code), Does.Contain("exit.replacement-required"));
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));

        var deleted = session.Apply(session.Snapshot.Revision, new DeleteRoomCommand("room-3", replacementExitRoomId: "room-2"));
        Assert.That(deleted.Success, Is.True, Diagnostics(deleted.Diagnostics));
        Assert.That(deleted.Value!.Document!.ExitRoomId, Is.EqualTo("room-2"));
        Assert.That(deleted.Value.Document.Rooms.Single(item => item.Id == "room-2").Role, Is.EqualTo(RoomRole.Exit));
        Assert.That(deleted.Value.Document.Connections.Select(item => item.Id), Is.EqualTo(new[] { "connection-1" }));
        var undo = session.Undo(deleted.Value.Revision);
        Assert.That(_codec.WriteCanonical(undo.Value!.Document!), Is.EqualTo(before));
        Assert.That(undo.Value.Document!.ExitRoomId, Is.EqualTo("room-3"));
    }

    [Test]
    public void DeleteProtectedRoom_WhenNoValidReplacementCanExist_RejectsWithoutMutation()
    {
        var document = ConnectedDocument(2);
        var session = NewSession(document);
        session.MarkSaved(document);
        var before = _codec.WriteCanonical(document);
        var revision = session.Snapshot.Revision;

        var rejected = session.Apply(revision, new DeleteRoomCommand("room-1", replacementEntryRoomId: "room-2"));

        Assert.That(rejected.Success, Is.False);
        Assert.That(rejected.Diagnostics.Select(item => item.Code), Does.Contain("rooms.count"));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(revision));
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(session.Snapshot.CanUndo, Is.False);
        Assert.That(_codec.WriteCanonical(session.Snapshot.Document!), Is.EqualTo(before));
    }

    [Test]
    public void V2Validator_RejectsUnknownRoomRoleAndDraftDoesNotRelaxLocalGeometry()
    {
        var document = ConnectedDocument(2);
        var draft = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, document.Doors, 2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var invalidRoleRooms = draft.Rooms.Select(room => room.Id == "room-2"
            ? new RoomModel(room.Id, room.FloorId, room.Polygon, (RoomRole)88, room.ParentRoomId,
                room.RoomDefinitionId, room.ContentSnapshot, room.LabelOverride)
            : room).ToArray();
        var invalidRole = draft.WithEditingState(invalidRoleRooms, draft.EntryRoomId, draft.ExitRoomId,
            draft.Connections, draft.Corridors, draft.Doors, 2, draft.GeometryProfile, DungeonDocumentState.Draft);

        var diagnostics = DungeonValidator.Validate(invalidRole);

        Assert.That(diagnostics.Select(item => item.Code), Does.Contain("room.role-invalid"));
        var invalidRing = new PolygonCm(new[]
        {
            new PointCm(1_000, 0), new PointCm(1_500, 500), new PointCm(1_000, 500), new PointCm(1_500, 0)
        });
        var invalidGeometryRooms = draft.Rooms.Select(room => room.Id == "room-2" ? room.WithPolygon(invalidRing) : room).ToArray();
        var invalidGeometry = draft.WithEditingState(invalidGeometryRooms, draft.EntryRoomId, draft.ExitRoomId,
            draft.Connections, draft.Corridors, draft.Doors, 2, draft.GeometryProfile, DungeonDocumentState.Draft);
        Assert.That(DungeonValidator.Validate(invalidGeometry).Select(item => item.Code), Does.Contain("geometry.simple"));
    }

    private EditorSession NewSession(DungeonDocument document)
    {
        var session = new EditorSession(_codec);
        var result = session.Replace(session.Snapshot.Revision, document, asSaved: true);
        Assert.That(result.Success, Is.True, Diagnostics(result.Diagnostics));
        return session;
    }

    private static DungeonDocument ConnectedDocument(int roomCount)
    {
        if (roomCount is < 2 or > 3) throw new ArgumentOutOfRangeException(nameof(roomCount));
        var generated = new StudioProjectService(new ProjectJsonCodec()).Generate(42, TestSupport.LoadPack());
        Assert.That(generated.Success, Is.True, Diagnostics(generated.Diagnostics));
        var source = generated.Value!;
        const string floorId = "floor-test";
        var rooms = Enumerable.Range(0, roomCount).Select(index => new RoomModel(
            "room-" + (index + 1), floorId, Rectangle(index * 1_000, 0, 500, 500),
            index == 0 ? RoomRole.Entrance : index == roomCount - 1 ? RoomRole.Exit : RoomRole.Room,
            null, "studio.test/room", new RoomContent("Room " + (index + 1), Array.Empty<string>()), null)).ToArray();
        var connections = new List<ConnectionModel>();
        var corridors = new List<CorridorModel>();
        var doors = new List<DoorModel>();
        for (var index = 0; index < roomCount - 1; index++)
        {
            var left = rooms[index];
            var right = rooms[index + 1];
            var connectionId = "connection-" + (index + 1);
            var corridorId = "corridor-" + (index + 1);
            var lower = string.CompareOrdinal(left.Id, right.Id) < 0 ? left.Id : right.Id;
            var upper = string.CompareOrdinal(left.Id, right.Id) < 0 ? right.Id : left.Id;
            connections.Add(new ConnectionModel(connectionId, lower, upper));
            corridors.Add(new CorridorModel(corridorId, connectionId, floorId, Rectangle((index + 1) * 1_000 - 500, 150, 500, 200)));
            var corridorLeft = (index + 1) * 1_000 - 500;
            var corridorRight = corridorLeft + 500;
            doors.Add(new DoorModel("door-" + (index * 2 + 1), left.Id, corridorId, floorId,
                new PointCm(corridorLeft, 150), new PointCm(corridorLeft, 350), "studio.test/door"));
            doors.Add(new DoorModel("door-" + (index * 2 + 2), right.Id, corridorId, floorId,
                new PointCm(corridorRight, 150), new PointCm(corridorRight, 350), "studio.test/door"));
        }
        return new DungeonDocument("project-test", "Geometry test", source.Origin, source.PackLock, source.Appearance,
            new[] { new FloorModel(floorId, 0, "Ground") }, rooms, rooms[0].Id, rooms[^1].Id,
            connections, corridors, doors);
    }

    private static DungeonDocument PassageWithCenterBlocked()
    {
        var generated = new StudioProjectService(new ProjectJsonCodec()).Generate(42, TestSupport.LoadPack());
        Assert.That(generated.Success, Is.True, Diagnostics(generated.Diagnostics));
        var source = generated.Value!;
        const string floorId = "floor-test";
        var rooms = new[]
        {
            new RoomModel("route-a", floorId, Rectangle(0, 0, 500, 500), RoomRole.Entrance,
                null, "studio.test/room", new RoomContent("Entrance", Array.Empty<string>()), null),
            new RoomModel("route-b", floorId, Rectangle(1_500, 0, 500, 500), RoomRole.Exit,
                null, "studio.test/room", new RoomContent("Exit", Array.Empty<string>()), null),
            new RoomModel("route-blocker", floorId, Rectangle(700, 0, 200, 250), RoomRole.Room,
                null, "studio.test/room", new RoomContent("Blocker", Array.Empty<string>()), null)
        };
        var document = new DungeonDocument("project-route", "Alternate route test", source.Origin, source.PackLock,
            source.Appearance, new[] { new FloorModel(floorId, 0, "Ground") }, rooms, "route-a", "route-b",
            Array.Empty<ConnectionModel>(), Array.Empty<CorridorModel>(), Array.Empty<DoorModel>());
        return document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections, document.Corridors, document.Doors, 2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
    }

    private DungeonDocument ManualDraft(params RoomModel[] rooms) =>
        ManualDraft(new StudioProjectService(_codec).CreateBlank(), rooms);

    private static DungeonDocument ManualDraft(DungeonDocument blank, params RoomModel[] rooms)
    {
        var materialized = rooms.Select(room => new RoomModel(room.Id, blank.Floors.Single().Id, room.Polygon,
            room.Role, room.ParentRoomId, room.RoomDefinitionId, room.ContentSnapshot, room.LabelOverride)).ToArray();
        return blank.WithEditingState(materialized, materialized.Single(room => room.Role == RoomRole.Entrance).Id,
            materialized.Single(room => room.Role == RoomRole.Exit).Id, Array.Empty<ConnectionModel>(),
            Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(), 2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
    }

    private static DungeonDocument AddConnection(DungeonDocument document, RoomModel roomA, RoomModel roomB,
        DirectPassageRoute route, string connectionId, string corridorId, string doorAId, string doorBId)
    {
        var from = string.CompareOrdinal(roomA.Id, roomB.Id) < 0 ? roomA.Id : roomB.Id;
        var to = string.CompareOrdinal(roomA.Id, roomB.Id) < 0 ? roomB.Id : roomA.Id;
        var connection = new ConnectionModel(connectionId, from, to);
        var corridor = new CorridorModel(corridorId, connectionId, roomA.FloorId, route.CorridorPolygon);
        static (PointCm A, PointCm B) Ordered(PointCm a, PointCm b) => a.CompareTo(b) <= 0 ? (a, b) : (b, a);
        var doorA = Ordered(route.RoomADoorA, route.RoomADoorB);
        var doorB = Ordered(route.RoomBDoorA, route.RoomBDoorB);
        var candidate = document.WithEditingState(document.Rooms, document.EntryRoomId, document.ExitRoomId,
            document.Connections.Append(connection), document.Corridors.Append(corridor),
            document.Doors.Append(new DoorModel(doorAId, roomA.Id, corridor.Id, roomA.FloorId, doorA.A, doorA.B, "studio.door/opening"))
                .Append(new DoorModel(doorBId, roomB.Id, corridor.Id, roomB.FloorId, doorB.A, doorB.B, "studio.door/opening")),
            2, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        return new ProjectJsonCodec().FinalizeGeneration(candidate);
    }

    private static RoomModel TestRoom(string id, PolygonCm polygon, RoomRole role, string label) =>
        new(id, "floor-ground-v1-test", PolygonGeometry.Normalize(polygon.Vertices), role, null,
            "studio.test/room", new RoomContent(label, Array.Empty<string>()), null);

    private static PolygonCm Rectangle(int x, int y, int width, int height) => new(new[]
    {
        new PointCm(x, y), new PointCm(x + width, y), new PointCm(x + width, y + height), new PointCm(x, y + height)
    });

    private static string Diagnostics(IEnumerable<Diagnostic> diagnostics) =>
        string.Join(Environment.NewLine, diagnostics);
}
