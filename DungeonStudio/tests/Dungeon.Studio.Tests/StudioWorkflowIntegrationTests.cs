using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Integration")]
public sealed class StudioWorkflowIntegrationTests
{
    [Test]
    public async Task GenerateEditSaveAndReload_PreservesExactProjectAndStartsClean()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "seed-42.dungeon.json");
        var picker = new FakePicker { SavePath = path };
        var firstEditor = TestSupport.CreateViewModel(picker);
        firstEditor.Seed = "42";
        await firstEditor.GenerateAsync();
        Assert.That(firstEditor.Document, Is.Not.Null);
        Assert.That(firstEditor.Document!.Rooms.Count, Is.GreaterThan(1));
        Assert.That(firstEditor.Document.Connections.Count, Is.GreaterThan(0));

        var selectedRoom = firstEditor.Document.Rooms.First(room => room.Role == RoomRole.Room);
        firstEditor.SelectRoom(selectedRoom.Id);
        firstEditor.LabelText = "Vault of the Ember Crown";
        firstEditor.ApplyLabel();
        Assert.That(firstEditor.IsDirty, Is.True);
        Assert.That(firstEditor.CanUndo, Is.True);

        await firstEditor.SaveAsync(saveAs: true);

        Assert.That(File.Exists(path), Is.True);
        Assert.That(firstEditor.ProjectPath, Is.EqualTo(Path.GetFullPath(path)));
        Assert.That(firstEditor.IsDirty, Is.False);
        Assert.That(firstEditor.ProjectText, Does.Contain("Saved"));
        var savedBytes = await File.ReadAllBytesAsync(path);
        var savedDocument = firstEditor.Document!;
        var codec = new ProjectJsonCodec();
        Assert.That(savedBytes, Is.EqualTo(codec.WriteCanonical(savedDocument)));

        var reopenPicker = new FakePicker { OpenPath = path };
        var reopenedEditor = TestSupport.CreateViewModel(reopenPicker);
        await reopenedEditor.OpenAsync();

        Assert.That(reopenPicker.OpenCalls, Is.EqualTo(1));
        Assert.That(reopenedEditor.Document, Is.Not.Null);
        Assert.That(reopenedEditor.IsDirty, Is.False);
        Assert.That(reopenedEditor.ProjectText, Does.Contain("Saved"));
        Assert.That(codec.WriteCanonical(reopenedEditor.Document!), Is.EqualTo(savedBytes));
        Assert.That(reopenedEditor.Document!.Rooms.Select(room => room.Id), Is.EqualTo(savedDocument.Rooms.Select(room => room.Id)));
        Assert.That(reopenedEditor.Document.Rooms.Select(room => Geometry(room.Polygon)),
            Is.EqualTo(savedDocument.Rooms.Select(room => Geometry(room.Polygon))));
        Assert.That(reopenedEditor.Document.Connections.Select(connection => (connection.Id, connection.FromRoomId, connection.ToRoomId)),
            Is.EqualTo(savedDocument.Connections.Select(connection => (connection.Id, connection.FromRoomId, connection.ToRoomId))));
        Assert.That(reopenedEditor.Document.Rooms.Select(room => room.DisplayLabel),
            Is.EqualTo(savedDocument.Rooms.Select(room => room.DisplayLabel)));
        Assert.That(reopenedEditor.Document.Rooms.Single(room => room.Id == selectedRoom.Id).DisplayLabel,
            Is.EqualTo("Vault of the Ember Crown"));
    }

    [Test]
    public async Task SaveCancellationAndWriteFailure_KeepUnsavedChangesTracked()
    {
        using var temp = new TempDirectory();
        var picker = new FakePicker();
        var recent = new FakeRecentProjectsStore();
        var viewModel = TestSupport.CreateViewModel(picker, recentProjectsStore: recent);
        await viewModel.GenerateAsync();
        var room = viewModel.Document!.Rooms[0];
        viewModel.SelectRoom(room.Id);
        viewModel.LabelText = "Unsaved label";
        viewModel.ApplyLabel();
        Assert.That(viewModel.IsDirty, Is.True);

        await viewModel.SaveAsync(saveAs: true); // null selection models a canceled native picker.
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(recent.Load(), Is.Empty, "Canceling a save is not successful project activity.");

        var blocked = Path.Combine(temp.Path, "blocked.dungeon.json");
        Directory.CreateDirectory(blocked);
        picker.SavePath = blocked;
        await viewModel.SaveAsync(saveAs: true);
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.ProjectPath, Is.Null);
        Assert.That(viewModel.StatusIsError, Is.True);
        Assert.That(recent.Load(), Is.Empty, "A failed file write must not add a recent project.");
    }

    [Test]
    public async Task CancelingOpenPicker_LeavesStartupStateAndRecentProjectsUntouched()
    {
        var picker = new FakePicker { OpenPath = null };
        var recent = new FakeRecentProjectsStore();
        var viewModel = TestSupport.CreateViewModel(picker, recentProjectsStore: recent);

        await viewModel.OpenAsync();

        Assert.That(picker.OpenCalls, Is.EqualTo(1));
        Assert.That(viewModel.HasDocument, Is.False);
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(recent.Load(), Is.Empty);
        Assert.That(viewModel.StatusIsError, Is.False);
    }

    [Test]
    public async Task MissingPackSaveInvalidLoadAndUnsavedCancellation_PreserveEditableDocument()
    {
        using var temp = new TempDirectory();
        var sourcePath = StudioViewModelTests.WriteGeneratedProject(temp.Path, 42);
        var savePath = Path.Combine(temp.Path, "without-pack.dungeon.json");
        var picker = new FakePicker { OpenPath = sourcePath, SavePath = savePath };
        var prompt = new FakePrompt { Choice = ReplaceProjectChoice.Cancel };
        var viewModel = new StudioViewModel(null, picker, prompt, recentProjectsStore: new FakeRecentProjectsStore());

        await viewModel.OpenAsync();
        Assert.That(viewModel.HasDocument, Is.True);
        Assert.That(viewModel.CanGenerate, Is.False);
        Assert.That(viewModel.CanRegenerate, Is.False);
        Assert.That(viewModel.IsDirty, Is.False);

        var room = viewModel.Document!.Rooms[0];
        viewModel.SelectRoom(room.Id);
        viewModel.LabelText = "Saved without the optional pack";
        viewModel.ApplyLabel();
        Assert.That(viewModel.IsDirty, Is.True);
        await viewModel.SaveAsync(saveAs: true);
        Assert.That(File.Exists(savePath), Is.True);
        Assert.That(viewModel.IsDirty, Is.False);

        viewModel.LabelText = "Pending edit";
        viewModel.ApplyLabel();
        var pendingDocument = viewModel.Document;
        picker.OpenPath = sourcePath;
        await viewModel.OpenAsync();
        Assert.That(prompt.Calls, Is.EqualTo(1));
        Assert.That(picker.OpenCalls, Is.EqualTo(1));
        Assert.That(viewModel.Document, Is.SameAs(pendingDocument));
        Assert.That(viewModel.IsDirty, Is.True);

        var invalidPath = Path.Combine(temp.Path, "invalid.dungeon.json");
        await File.WriteAllTextAsync(invalidPath, "{\"schemaVersion\":999}");
        prompt.Choice = ReplaceProjectChoice.Discard;
        picker.OpenPath = invalidPath;
        await viewModel.OpenAsync();
        Assert.That(viewModel.Document, Is.SameAs(pendingDocument));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.StatusIsError, Is.True);

        picker.OpenPath = Path.Combine(temp.Path, "missing.dungeon.json");
        await viewModel.OpenAsync();
        Assert.That(viewModel.Document, Is.SameAs(pendingDocument));
        Assert.That(viewModel.IsDirty, Is.True);

        picker.OpenPath = savePath;
        await viewModel.OpenAsync();
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel,
            Is.EqualTo("Saved without the optional pack"));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(viewModel.CanGenerate, Is.False);
    }

    [Test]
    public async Task AddDisconnectedRoom_SaveAndReopen_PreservesV2DraftGeometryAndStartsClean()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "manual-draft.dungeon.json");
        var picker = new FakePicker { SavePath = path };
        var editor = TestSupport.CreateViewModel(picker);
        await editor.GenerateAsync();
        var original = editor.Document!;
        var maxX = original.Rooms.Concat<RoomModel>(Array.Empty<RoomModel>()).SelectMany(room => room.Polygon.Vertices)
            .Concat(original.Corridors.SelectMany(corridor => corridor.Polygon.Vertices)).Max(point => point.X);
        var maxY = original.Rooms.Concat<RoomModel>(Array.Empty<RoomModel>()).SelectMany(room => room.Polygon.Vertices)
            .Concat(original.Corridors.SelectMany(corridor => corridor.Polygon.Vertices)).Max(point => point.Y);
        editor.CreateRoomFromCanvas(new PointCm(maxX + 1_000, maxY + 1_000), new PointCm(maxX + 1_500, maxY + 1_500));

        Assert.That(editor.Document!.Rooms.Count, Is.EqualTo(original.Rooms.Count + 1));
        Assert.That(editor.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(editor.Document.SchemaVersion, Is.EqualTo(2));
        Assert.That(editor.IsDirty, Is.True);
        Assert.That(editor.ProjectText, Does.Contain("DRAFT"));
        var created = editor.Document.Rooms.Single(room => !original.Rooms.Any(old => old.Id == room.Id));
        Assert.That(created.Polygon.Vertices.Count, Is.EqualTo(4));
        Assert.That(editor.Document.Rooms.Where(room => original.Rooms.Any(old => old.Id == room.Id)).Select(room => room.Id),
            Is.EquivalentTo(original.Rooms.Select(room => room.Id)));

        await editor.SaveAsync(saveAs: true);
        Assert.That(editor.IsDirty, Is.False);
        var savedBytes = await File.ReadAllBytesAsync(path);
        var freshEditor = TestSupport.CreateViewModel(new FakePicker { OpenPath = path });
        await freshEditor.OpenAsync();

        Assert.That(freshEditor.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(freshEditor.Document.SchemaVersion, Is.EqualTo(2));
        Assert.That(freshEditor.IsDirty, Is.False);
        Assert.That(freshEditor.ProjectText, Does.Contain("DRAFT"));
        Assert.That(new ProjectJsonCodec().WriteCanonical(freshEditor.Document), Is.EqualTo(savedBytes));
        Assert.That(freshEditor.Document.Rooms.Single(room => room.Id == created.Id).Polygon.Vertices,
            Is.EqualTo(created.Polygon.Vertices));
    }

    [Test]
    public async Task BlankDraft_SaveEmptyThenCreateRoomsAndReopen_PreservesDraftAndAccessRoles()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "blank.dungeon.json");
        var recent = new FakeRecentProjectsStore();
        var prompt = new FakePrompt { Choice = ReplaceProjectChoice.Cancel };
        var editor = TestSupport.CreateViewModel(new FakePicker { SavePath = path }, prompt, recentProjectsStore: recent);

        await editor.NewBlankAsync();
        Assert.That(editor.Document, Is.Not.Null);
        Assert.That(editor.Document!.Rooms, Is.Empty, "Blank projects contain no placeholder rooms.");
        Assert.That(editor.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(editor.Scene!.Fills, Is.Empty);
        Assert.That(editor.IsDirty, Is.True);
        await editor.SaveAsync(saveAs: true);
        Assert.That(editor.IsDirty, Is.False);
        Assert.That(recent.Load().Select(entry => entry.Path), Does.Contain(Path.GetFullPath(path)));

        var emptyBytes = await File.ReadAllBytesAsync(path);
        var emptyReopen = TestSupport.CreateViewModel(recentProjectsStore: recent);
        await emptyReopen.OpenPathAsync(path);
        Assert.That(emptyReopen.Document!.Rooms, Is.Empty);
        Assert.That(emptyReopen.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(emptyReopen.IsDirty, Is.False);
        Assert.That(new ProjectJsonCodec().WriteCanonical(emptyReopen.Document), Is.EqualTo(emptyBytes));

        editor.CreateRoomFromCanvas(new PointCm(0, 0), new PointCm(500, 500));
        var entranceId = editor.SelectedRoomId!;
        editor.SetSelectedRoomRole(RoomRole.Entrance);
        var pendingDraft = editor.Document;
        await editor.NewBlankAsync();
        Assert.That(prompt.Calls, Is.EqualTo(1));
        Assert.That(editor.Document, Is.SameAs(pendingDraft), "Canceling replacement must preserve the edited draft.");
        Assert.That(editor.IsDirty, Is.True);
        editor.CreateRoomFromCanvas(new PointCm(1_000, 0), new PointCm(1_500, 500));
        var exitId = editor.SelectedRoomId!;
        editor.SetSelectedRoomRole(RoomRole.Exit);
        Assert.That(editor.Document!.EntryRoomId, Is.EqualTo(entranceId));
        Assert.That(editor.Document.ExitRoomId, Is.EqualTo(exitId));
        Assert.That(editor.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(editor.CanUndo, Is.True);
        await editor.SaveAsync(saveAs: false);
        Assert.That(editor.IsDirty, Is.False);

        var savedDocument = editor.Document!;
        var reopened = TestSupport.CreateViewModel(recentProjectsStore: recent);
        await reopened.OpenPathAsync(path);
        Assert.That(reopened.IsDirty, Is.False);
        Assert.That(reopened.Document!.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(reopened.Document.Rooms.Select(room => room.Id), Is.EquivalentTo(savedDocument.Rooms.Select(room => room.Id)));
        foreach (var room in savedDocument.Rooms)
            Assert.That(reopened.Document.Rooms.Single(item => item.Id == room.Id).Polygon.Vertices, Is.EqualTo(room.Polygon.Vertices));
        Assert.That(reopened.Document.Rooms.Single(room => room.Id == entranceId).Role, Is.EqualTo(RoomRole.Entrance));
        Assert.That(reopened.Document.Rooms.Single(room => room.Id == exitId).Role, Is.EqualTo(RoomRole.Exit));
        Assert.That(new ProjectJsonCodec().WriteCanonical(reopened.Document), Is.EqualTo(new ProjectJsonCodec().WriteCanonical(savedDocument)));
    }

    [Test]
    public void JsonRecentProjectsStore_SortsSuccessfulActivityDeduplicatesAndHandlesMissingOrCorruptMetadata()
    {
        using var temp = new TempDirectory();
        var metadataPath = Path.Combine(temp.Path, "recent-projects.json");
        var firstPath = Path.Combine(temp.Path, "first.dungeon.json");
        var secondPath = Path.Combine(temp.Path, "second.dungeon.json");
        File.WriteAllText(firstPath, "first");
        File.WriteAllText(secondPath, "second");
        var store = new JsonRecentProjectsStore(metadataPath);

        store.RecordSuccessfulActivity(firstPath);
        store.RecordSuccessfulActivity(secondPath);
        store.RecordSuccessfulActivity(firstPath);

        var recent = store.Load();
        Assert.That(recent.Select(entry => entry.Path), Is.EqualTo(new[] { Path.GetFullPath(firstPath), Path.GetFullPath(secondPath) }));
        Assert.That(recent.Select(entry => entry.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count(), Is.EqualTo(2));

        var older = DateTimeOffset.UtcNow.AddHours(-2);
        var newer = older.AddHours(1);
        var missingPath = Path.Combine(temp.Path, "missing.dungeon.json");
        var duplicateMetadata = System.Text.Json.JsonSerializer.Serialize(new
        {
            schemaVersion = 1,
            entries = new[]
            {
                new { path = firstPath, lastActivityUtc = older },
                new { path = firstPath.ToUpperInvariant(), lastActivityUtc = newer },
                new { path = missingPath, lastActivityUtc = newer.AddHours(1) }
            }
        });
        File.WriteAllText(metadataPath, duplicateMetadata);
        var normalized = store.Load();
        Assert.That(normalized.Count, Is.EqualTo(1));
        Assert.That(normalized[0].Path, Is.EqualTo(Path.GetFullPath(firstPath)).Using(StringComparer.OrdinalIgnoreCase));
        Assert.That(normalized[0].LastActivityUtc, Is.EqualTo(newer));

        File.Delete(secondPath);
        Assert.That(StringComparer.OrdinalIgnoreCase.Equals(store.Load().Single().Path, Path.GetFullPath(firstPath)), Is.True);

        const string corrupt = "{ this is not valid JSON";
        File.WriteAllText(metadataPath, corrupt);
        Assert.That(store.Load(), Is.Empty);
        Assert.That(File.ReadAllText(metadataPath), Is.EqualTo(corrupt), "Reading corrupt MRU metadata must not overwrite it.");
        store.RecordSuccessfulActivity(firstPath);
        Assert.That(store.Load().Select(entry => entry.Path), Is.EqualTo(new[] { Path.GetFullPath(firstPath) }));

        for (var index = 0; index < 12; index++)
        {
            var path = Path.Combine(temp.Path, $"recent-{index}.dungeon.json");
            File.WriteAllText(path, index.ToString(System.Globalization.CultureInfo.InvariantCulture));
            store.RecordSuccessfulActivity(path);
        }
        var capped = store.Load();
        Assert.That(capped, Has.Count.EqualTo(10));
        Assert.That(capped[0].Path,
            Is.EqualTo(Path.GetFullPath(Path.Combine(temp.Path, "recent-11.dungeon.json"))));
        Assert.That(new JsonRecentProjectsStore(metadataPath).Load().Select(item => item.Path),
            Is.EqualTo(capped.Select(item => item.Path)), "The 10 most recent paths persist across store instances.");
        store.Clear();
        Assert.That(store.Load(), Is.Empty);
    }

    private static string Geometry(PolygonCm polygon) =>
        string.Join(";", polygon.Vertices.Select(point => point.X + "," + point.Y));
}
