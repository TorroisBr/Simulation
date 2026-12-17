using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture]
public sealed class ContentAuthoringTests
{
    private readonly ProjectJsonCodec _codec = new();

    private DungeonDocument Generate()
    {
        var result = new StudioProjectService(_codec).Generate(42, TestSupport.LoadPack());
        Assert.That(result.Success, Is.True, string.Join("; ", result.Diagnostics));
        return result.Value!;
    }

    private static void Apply(EditorSession session, EditorCommand command)
    {
        var result = session.Apply(session.Snapshot.Revision, command);
        Assert.That(result.Success, Is.True, string.Join("; ", result.Diagnostics));
    }

    [Test]
    public void AuthoredChain_RoundTripsWithoutChangingTopology_AndRepairsOnlyExplicitly()
    {
        var source = Generate();
        var room = source.Rooms[0].Id;
        var door = source.Doors[0];
        var session = new EditorSession(_codec);
        Assert.That(session.Replace(0, source, true).Success, Is.True);
        var original = _codec.WriteCanonical(source);
        Apply(session, new EditRoomAuthoringCommand(room, "A stone room", "Vault"));
        Assert.That(session.Snapshot.Document!.SchemaVersion, Is.EqualTo(6));
        var migration = session.Undo(session.Snapshot.Revision);
        Assert.That(_codec.WriteForEditor(migration.Value!.Document!), Is.EqualTo(original));
        Assert.That(migration.Value.IsDirty, Is.False);
        Assert.That(session.Redo(migration.Value.Revision).Success, Is.True);

        Apply(session, new CreateAuthoredContentCommand(new("chest", AuthoredContentKind.Container,
            "Chest", "", new(ContentOwnerKind.Room, room), null)));
        Apply(session, new CreateDoorMechanismCommand(new("mechanism", door.Id, "Latch", "Iron latch")));
        Apply(session, new CreateAuthoredContentCommand(new("key", AuthoredContentKind.Object, "Key", "",
            new(ContentOwnerKind.Container, "chest"), new(ContentReferenceKind.Mechanism, "mechanism"))));
        var authored = session.Snapshot.Document!;
        Assert.That(authored.Connections.Select(x => x.Id), Is.EquivalentTo(source.Connections.Select(x => x.Id)));
        Assert.That(authored.Corridors.Select(x => x.Id), Is.EquivalentTo(source.Corridors.Select(x => x.Id)));
        Assert.That(authored.Doors.Select(x => x.Id), Is.EquivalentTo(source.Doors.Select(x => x.Id)));
        Assert.That(ContentNavigation.Describe(authored, new(ContentReferenceKind.Mechanism, "mechanism")),
            Does.Contain(door.Id).And.Contain("Passage"));
        var bytes = _codec.WriteForEditor(authored);
        var reopened = _codec.ReadForAuthoring(bytes);
        Assert.That(reopened.Success, Is.True, string.Join("; ", reopened.Diagnostics));
        Assert.That(_codec.WriteForEditor(reopened.Value!), Is.EqualTo(bytes));
        Assert.That(_codec.ReadAndValidate(bytes).Success, Is.False);
        Assert.That(DungeonValidator.ValidateForSimulation(authored), Is.Not.Empty);

        var before = session.Snapshot;
        var invalid = session.Apply(before.Revision, new EditDoorMechanismDescriptionCommand(
            new("mechanism", source.Doors.First(x => x.Id != door.Id).Id, "Latch", "")));
        Assert.That(invalid.Success, Is.False);
        Assert.That(session.Snapshot.Revision, Is.EqualTo(before.Revision));
        var blocked = session.Apply(before.Revision, new DeleteAuthoredContentCommand("chest"));
        Assert.That(blocked.Success, Is.False);
        Apply(session, new DeleteDoorMechanismCommand("mechanism"));
        var unresolved = session.Snapshot.Document!;
        Assert.That(ContentNavigation.Describe(unresolved, unresolved.AuthoredContents.Single(x => x.Id == "key").Reference!),
            Does.Contain("Unresolved mechanism"));
        Apply(session, new EditAuthoredContentCommand(unresolved.AuthoredContents.Single(x => x.Id == "key") with { Name = "Old key" }));
        Assert.That(session.Apply(session.Snapshot.Revision,
            new CreateDoorMechanismCommand(new("mechanism", door.Id, "Replacement", ""))).Success, Is.False);
        Apply(session, new EditAuthoredContentCommand(session.Snapshot.Document!.AuthoredContents.Single(x => x.Id == "key")
            with { Reference = new(ContentReferenceKind.Door, door.Id) }));
        Assert.That(session.Undo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(session.Snapshot.Document!.AuthoredContents.Single(x => x.Id == "key").Reference!.Id, Is.EqualTo("mechanism"));
        Assert.That(new StudioProjectService(_codec).Regenerate(authored, TestSupport.LoadPack()).Success, Is.False);
    }

    [Test]
    public void DeletedDoorRemainsUnresolved_AndMismatchedEndpointDoesNotInferDestination()
    {
        var source = Generate();
        var door = source.Doors[0];
        var session = new EditorSession(_codec);
        Assert.That(session.Replace(0, source, true).Success, Is.True);
        Apply(session, new CreateAuthoredContentCommand(new("key", AuthoredContentKind.Object, "Key", "",
            new(ContentOwnerKind.Room, door.RoomId), new(ContentReferenceKind.Door, door.Id))));
        var doc = session.Snapshot.Document!;
        var corridor = doc.Corridors.Single(x => x.Id == door.CorridorId);
        var edge = doc.Connections.Single(x => x.Id == corridor.ConnectionId);
        var otherRoom = doc.Rooms.First(x => x.Id != edge.FromRoomId && x.Id != edge.ToRoomId);
        var mismatched = new DoorModel(door.Id, otherRoom.Id, door.CorridorId, door.FloorId, door.A, door.B, door.DoorDefinitionId);
        var draft = doc.WithEditingState(doc.Rooms, doc.EntryRoomId, doc.ExitRoomId, doc.Connections, doc.Corridors,
            doc.Doors.Select(x => x.Id == door.Id ? mismatched : x), 6, doc.GeometryProfile, DungeonDocumentState.Draft);
        Assert.That(ContentNavigation.Describe(draft, new(ContentReferenceKind.Door, door.Id)),
            Does.Contain(door.Id).And.Contain("Destination context unavailable"));
        Assert.That(ContentNavigation.Describe(draft, new(ContentReferenceKind.Door, "missing")),
            Does.Contain("Unresolved door"));
        Apply(session, new DeleteConnectionCommand(edge.Id));
        Assert.That(session.Snapshot.Document!.AuthoredContents.Single().Reference!.Id, Is.EqualTo(door.Id));
        Assert.That(ContentNavigation.Describe(session.Snapshot.Document, new(ContentReferenceKind.Door, door.Id)),
            Does.Contain("Unresolved door"));
        Assert.That(session.Undo(session.Snapshot.Revision).Success, Is.True);
    }

    [Test]
    public void LegacyNameEditDoesNotMigrate_AndGeometryEditsKeepContent()
    {
        var source = Generate();
        var session = new EditorSession(_codec);
        Assert.That(session.Replace(0, source, true).Success, Is.True);
        var room = source.Rooms[0].Id;
        Apply(session, new EditRoomLabelCommand(room, "Hall"));
        Assert.That(session.Snapshot.Document!.SchemaVersion, Is.EqualTo(source.SchemaVersion));
        Apply(session, new EditRoomAuthoringCommand(room, "Description", "Purpose"));
        Apply(session, new EditRoomLabelCommand(room, "Hall two"));
        Assert.That(session.Snapshot.Document!.SchemaVersion, Is.EqualTo(6));
        Assert.That(session.Snapshot.Document.RoomTexts.Single().Description, Is.EqualTo("Description"));
        var bytes = _codec.WriteForEditor(session.Snapshot.Document);
        Assert.That(_codec.ReadForAuthoring(bytes).Success, Is.True);
        var before = session.Snapshot;
        var noop = session.Apply(before.Revision, new EditRoomAuthoringCommand(room, "Description", "Purpose"));
        Assert.That(noop.Value!.Revision, Is.EqualTo(before.Revision));
        var invalid = session.Apply(before.Revision, new EditRoomAuthoringCommand(room, new string('x', 4097), ""));
        Assert.That(invalid.Success, Is.False);
        Assert.That(session.Snapshot.Revision, Is.EqualTo(before.Revision));
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task Studio_AuthoredContentKeepsSelectionAndBlocksCleanRegeneration()
    {
        using var temp = new TempDirectory();
        var picker = new FakePicker { SavePath = Path.Combine(temp.Path, "authored.dungeon.json") };
        var studio = TestSupport.CreateViewModel(picker: picker);
        await studio.GenerateAsync();
        var room = studio.Document!.Rooms[0].Id;
        studio.SelectRoom(room);
        Assert.That(studio.ApplyContentCommand(new EditRoomAuthoringCommand(room, "Room description", "Purpose")), Is.True);
        Assert.That(studio.SelectedRoomId, Is.EqualTo(room));
        Assert.That(studio.CanRegenerate, Is.False);
        await studio.SaveAsync(saveAs: true);
        Assert.That(studio.IsDirty, Is.False);
        Assert.That(new ProjectJsonCodec().ReadForAuthoring(File.ReadAllBytes(picker.SavePath!)).Success, Is.True);
        var snapshot = studio.Document;
        await studio.RegenerateAsync();
        Assert.That(studio.Document, Is.SameAs(snapshot));
        await studio.GenerateAsync();
        await studio.NewBlankAsync();
        Assert.That(studio.Document, Is.SameAs(snapshot));
        studio.Undo();
        Assert.That(studio.Document!.SchemaVersion, Is.Not.EqualTo(6));
        studio.Redo();
        Assert.That(studio.Document!.RoomTexts.Single().RoomId, Is.EqualTo(room));
    }

    [Test]
    public void ParallelDoors_KeepExactBindingAfterReopenAndDeletion()
    {
        var session = new EditorSession(_codec);
        var blank = new StudioProjectService(_codec).CreateBlank();
        Assert.That(session.Replace(0, blank, true).Success, Is.True);
        static PolygonCm Rectangle(int x) => new(new[]
        {
            new PointCm(x, 0), new PointCm(x + 1000, 0), new PointCm(x + 1000, 4000), new PointCm(x, 4000)
        });
        Apply(session, new CreateRoomCommand("room-a", Rectangle(0), "Room A"));
        Apply(session, new SetRoomRoleCommand("room-a", RoomRole.Entrance));
        Apply(session, new CreateRoomCommand("room-b", Rectangle(2500), "Room B"));
        Apply(session, new SetRoomRoleCommand("room-b", RoomRole.Exit));
        Apply(session, new CreateConnectionCommand("room-a", "room-b", "connection-1", "corridor-1", "door-1a", "door-1b"));
        Apply(session, new CreateConnectionCommand("room-a", "room-b", "connection-2", "corridor-2", "door-2a", "door-2b"));
        Apply(session, new CreateDoorMechanismCommand(new("mechanism-2", "door-2a", "Latch", "")));
        Apply(session, new CreateAuthoredContentCommand(new("key", AuthoredContentKind.Object, "Key", "",
            new(ContentOwnerKind.Room, "room-a"), new(ContentReferenceKind.Mechanism, "mechanism-2"))));
        var bytes = _codec.WriteForEditor(session.Snapshot.Document!);
        var read = _codec.ReadForAuthoring(bytes);
        Assert.That(read.Success, Is.True, string.Join("; ", read.Diagnostics));
        Assert.That(ContentNavigation.Describe(read.Value!, new(ContentReferenceKind.Mechanism, "mechanism-2")),
            Does.Contain("door-2a").And.Contain("connection-2").And.Not.Contain("connection-1"));
        var reopened = new EditorSession(_codec);
        Assert.That(reopened.ReplaceForAuthoring(0, read.Value!, true).Success, Is.True);
        Apply(reopened, new DeleteConnectionCommand("connection-2"));
        Assert.That(reopened.Snapshot.Document!.Connections.Single().Id, Is.EqualTo("connection-1"));
        Assert.That(ContentNavigation.Describe(reopened.Snapshot.Document, new(ContentReferenceKind.Mechanism, "mechanism-2")),
            Does.Contain("Unresolved door").And.Contain("door-2a"));
        Assert.That(reopened.Undo(reopened.Snapshot.Revision).Success, Is.True);
        Assert.That(_codec.WriteForEditor(reopened.Snapshot.Document!), Is.EqualTo(bytes));
    }

    [Test]
    public void InvalidOwnershipAndDuplicateMechanism_RejectAtomically()
    {
        var source = Generate();
        var session = new EditorSession(_codec);
        Assert.That(session.Replace(0, source, true).Success, Is.True);
        var before = session.Snapshot;
        var rejected = session.Apply(before.Revision, new CreateAuthoredContentCommand(new("bad", AuthoredContentKind.Container,
            "Chest", "", new(ContentOwnerKind.Container, "bad"), null)));
        Assert.That(rejected.Success, Is.False);
        Assert.That(session.Snapshot.Revision, Is.EqualTo(before.Revision));
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Apply(session, new CreateDoorMechanismCommand(new("mechanism-a", source.Doors[0].Id, "Latch", "")));
        before = session.Snapshot;
        rejected = session.Apply(before.Revision, new CreateDoorMechanismCommand(new("mechanism-b", source.Doors[0].Id, "Other", "")));
        Assert.That(rejected.Success, Is.False);
        Assert.That(session.Snapshot.Revision, Is.EqualTo(before.Revision));
    }


    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task RoomInspector_AppliesDescriptionThroughContextualControls()
    {
        var studio = TestSupport.CreateViewModel();
        await studio.GenerateAsync();
        var room = studio.Document!.Rooms[0].Id;
        var window = new MainWindow(Array.Empty<string>(), studio);
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        studio.SelectRoom(room);
        var editor = window.ContentEditor!;
        Assert.That(editor.IsEffectivelyVisible, Is.True);
        var fields = editor.Children.OfType<Avalonia.Controls.TextBox>().ToArray();
        fields[0].Text = "A vaulted room";
        fields[1].Text = "Storage";
        var apply = editor.Children.OfType<Avalonia.Controls.Button>().Single(x =>
            Equals(x.Content, "Apply room description and purpose"));
        apply.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.That(studio.SelectedRoomId, Is.EqualTo(room));
        Assert.That(studio.Document!.RoomTexts.Single(), Is.EqualTo(new RoomAuthoringText(room, "A vaulted room", "Storage")));
        window.Close();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }


    [Test]
    public void RectangularMigration_ValidatesRouteControlsWithoutChangingProfile()
    {
        var source = Generate();
        Assert.That(source.SchemaVersion, Is.EqualTo(1));
        var session = new EditorSession(_codec);
        Assert.That(session.Replace(0, source, true).Success, Is.True);
        Apply(session, new EditRoomAuthoringCommand(source.Rooms[0].Id, "Text", ""));
        var authored = session.Snapshot.Document!;
        Assert.That(authored.GeometryProfile, Is.EqualTo(source.GeometryProfile));
        var corridor = authored.Corridors[0];
        var invalid = corridor.WithGeometry(corridor.Polygon, CorridorRoute.Manual(new[] { new PointCm(999999, 999999) }));
        var malformed = authored.WithEditingState(authored.Rooms, authored.EntryRoomId, authored.ExitRoomId,
            authored.Connections, authored.Corridors.Select(x => x.Id == corridor.Id ? invalid : x),
            authored.Doors, 6, authored.GeometryProfile, authored.DocumentState);
        Assert.That(DungeonValidator.Validate(malformed).Any(x => x.Code.StartsWith("route.", StringComparison.Ordinal)), Is.True);
        Assert.That(_codec.ReadForAuthoring(_codec.WriteForEditor(authored)).Success, Is.True);
    }

    [Test]
    public void Close_ResetsDocumentScopedIdentityReservations()
    {
        var session = new EditorSession(_codec);
        var blank = new StudioProjectService(_codec).CreateBlank();
        Assert.That(session.Replace(0, blank, true).Success, Is.True);
        static PolygonCm Rectangle() => new(new[] { new PointCm(0, 0), new PointCm(500, 0),
            new PointCm(500, 500), new PointCm(0, 500) });
        Apply(session, new CreateRoomCommand("room-reusable", Rectangle(), "Room"));
        Assert.That(session.Close(session.Snapshot.Revision).Success, Is.True);
        Assert.That(session.Replace(session.Snapshot.Revision, blank, true).Success, Is.True);
        Apply(session, new CreateRoomCommand("room-reusable", Rectangle(), "Room"));
        Apply(session, new EditRoomAuthoringCommand("room-reusable", "Text", ""));
        Apply(session, new CreateRoomCommand("other-room", new PolygonCm(new[] { new PointCm(1000, 0),
            new PointCm(1500, 0), new PointCm(1500, 500), new PointCm(1000, 500) }), "Other"));
        Assert.That(session.Snapshot.Document!.SchemaVersion, Is.EqualTo(6));
        Assert.That(session.Snapshot.Document.RoomTexts.Single().RoomId, Is.EqualTo("room-reusable"));
    }

}
