using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture]
public sealed class DungeonRouteQueryTests
{
    [Test]
    public void ParallelEdgesUseCanonicalIdentityAndDoNotMutateDocument()
    {
        var codec = new ProjectJsonCodec();
        var generated = new StudioProjectService(codec).Generate(42, TestSupport.LoadPack());
        Assert.That(generated.Success, Is.True);
        var source = generated.Value!;
        var rooms = source.Rooms.Where(r => r.FloorId == source.Rooms[0].FloorId).Take(3).ToArray();
        Assert.That(rooms.Length, Is.EqualTo(3));
        var floor = rooms[0].FloorId;
        var polygon = source.Corridors[0].Polygon;
        var edges = new[] {
            new ConnectionModel("z", rooms[0].Id, rooms[1].Id),
            new ConnectionModel("a", rooms[0].Id, rooms[1].Id)
        };
        var corridors = edges.Select(e => new CorridorModel("corridor-" + e.Id, e.Id, floor, polygon));
        var draft = source.WithEditingState(source.Rooms, source.EntryRoomId, source.ExitRoomId,
            edges, corridors, Array.Empty<DoorModel>(), 5, source.GeometryProfile, DungeonDocumentState.Draft);
        var noGeometry = draft.WithEditingState(draft.Rooms, draft.EntryRoomId, draft.ExitRoomId, edges, Array.Empty<CorridorModel>(), Array.Empty<DoorModel>(), 5, draft.GeometryProfile, DungeonDocumentState.Draft);
        Assert.That(DungeonRouteQuery.Find(noGeometry, floor, rooms[0].Id, rooms[1].Id).ConnectionIds, Is.EqualTo(new[] { "a" }));
        var before = codec.WriteForEditor(source);
        var route = DungeonRouteQuery.Find(draft, floor, rooms[0].Id, rooms[1].Id);
        Assert.That(route.Found, Is.True);
        Assert.That(route.ConnectionIds, Is.EqualTo(new[] { "a" }));
        Assert.That(DungeonRouteQuery.Find(draft, floor, rooms[1].Id, rooms[0].Id).ConnectionIds, Is.EqualTo(new[] { "a" }));
        Assert.That(DungeonRouteQuery.Find(draft, floor, rooms[0].Id, rooms[2].Id).Found, Is.False);
        Assert.That(DungeonRouteQuery.Find(draft, floor, rooms[0].Id, rooms[0].Id).ConnectionIds, Is.Empty);
        Assert.That(DungeonRouteQuery.Find(draft, "missing", rooms[0].Id, rooms[1].Id).Found, Is.False);
        Assert.That(codec.WriteForEditor(source), Is.EqualTo(before));
    }

    [Test]
    public void DraftQueryPreservesBytesAndEditorHistory()
    {
        var codec = new ProjectJsonCodec();
        var source = new StudioProjectService(codec).Generate(42, TestSupport.LoadPack()).Value!;
        var draft = source.WithEditingState(source.Rooms, source.EntryRoomId, source.ExitRoomId,
            source.Connections, source.Corridors, source.Doors, 5, "simple-polygon-single-floor/v1", DungeonDocumentState.Draft);
        var session = new EditorSession(codec);
        var replaced = session.Replace(0, draft, asSaved: true);
        Assert.That(replaced.Success, Is.True, string.Join(", ", replaced.Diagnostics));
        var before = session.Snapshot;
        var bytes = codec.WriteForEditor(before.Document!);
        var edge = draft.Connections[0];
        var floor = draft.Rooms.Single(r => r.Id == edge.FromRoomId).FloorId;
        Assert.That(DungeonRouteQuery.Find(before.Document!, floor, edge.FromRoomId, edge.ToRoomId).Found, Is.True);
        Assert.That(codec.WriteForEditor(session.Snapshot.Document!), Is.EqualTo(bytes));
        Assert.That(session.Snapshot.Revision, Is.EqualTo(before.Revision));
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(session.Undo(before.Revision).Success, Is.False);
        Assert.That(session.Apply(before.Revision, new EditRoomAuthoringCommand(edge.FromRoomId, "Edited", "Test")).Success, Is.True);
        var edited = session.Snapshot;
        Assert.That(DungeonRouteQuery.Find(edited.Document!, floor, edge.FromRoomId, edge.ToRoomId).Found, Is.True);
        Assert.That(session.Snapshot.Revision, Is.EqualTo(edited.Revision));
        Assert.That(session.Snapshot.IsDirty, Is.True);
        Assert.That(session.Undo(edited.Revision).Success, Is.True);
        var undone = session.Snapshot;
        DungeonRouteQuery.Find(undone.Document!, floor, edge.FromRoomId, edge.ToRoomId);
        Assert.That(session.Redo(undone.Revision).Success, Is.True);
    }

    [Avalonia.Headless.NUnit.AvaloniaTest]
    public async Task RouteEntriesNavigateAndClearOnDocumentEdit()
    {
        var codec = new ProjectJsonCodec();
        var source = new StudioProjectService(codec).Generate(42, TestSupport.LoadPack()).Value!;
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "route.dungeon.json");
        await File.WriteAllBytesAsync(path, codec.WriteCanonical(source));
        var vm = TestSupport.CreateViewModel();
        await vm.OpenPathAsync(path);
        var window = new MainWindow(Array.Empty<string>(), vm);
        window.Show();
        try
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var panel = window.RoutePanel!;
            var edge = source.Connections[0];
            var rooms = source.Rooms.OrderBy(r => r.Id, StringComparer.Ordinal).ToList();
            panel.FromBox.SelectedIndex = rooms.FindIndex(r => r.Id == edge.FromRoomId);
            panel.ToBox.SelectedIndex = rooms.FindIndex(r => r.Id == edge.ToRoomId);
            panel.Query();
            Assert.That(window.Canvas.RouteConnections, Does.Contain(edge.Id));
            Assert.That(panel.RouteEntries.Children.Count, Is.EqualTo(3));
            var passage = (Avalonia.Controls.Button)panel.RouteEntries.Children[1];
            passage.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
            Assert.That(vm.SelectedPassageId, Is.EqualTo(edge.Id));
            Assert.That(vm.IsDirty, Is.False);
            Assert.That(vm.ApplyContentCommand(new EditRoomAuthoringCommand(edge.FromRoomId, "Edited", "Test")), Is.True);
            Assert.That(window.Canvas.RouteConnections, Is.Empty);
            Assert.That(panel.RouteEntries.Children, Is.Empty);
        }
        finally { window.Close(); }
    }}
