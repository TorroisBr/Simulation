using System.Windows.Input;
using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

internal static class TestSupport
{
    public static LoadedCorePack LoadPack()
    {
        var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "content", "core");
        var result = ContentPackLoader.LoadBuiltInDirectory(path);
        Assert.That(result.Success, Is.True, string.Join(Environment.NewLine, result.Diagnostics));
        return result.Value!;
    }

    public static StudioViewModel CreateViewModel(FakePicker? picker = null, FakePrompt? prompt = null,
        LoadedCorePack? pack = null, FakeEditorActionPrompt? actionPrompt = null, FakeRecentProjectsStore? recentProjectsStore = null) =>
        new(pack ?? LoadPack(), picker ?? new FakePicker(), prompt ?? new FakePrompt(),
            editorActionPrompt: actionPrompt ?? new FakeEditorActionPrompt(),
            recentProjectsStore: recentProjectsStore ?? new FakeRecentProjectsStore());

    public static (DungeonDocument Document, string ConnectionId) CreateSplineDocument()
    {
        var codec = new ProjectJsonCodec();
        var projects = new StudioProjectService(codec);
        var generated = projects.Generate(42, LoadPack());
        if (!generated.Success || generated.Value == null)
            throw new InvalidOperationException("Could not create the spline UI test source: "
                + string.Join("; ", generated.Diagnostics));
        var source = generated.Value;
        foreach (var connection in source.Connections.OrderBy(item => item.Id, StringComparer.Ordinal))
        {
            var corridor = source.Corridors.Single(item => item.ConnectionId == connection.Id);
            var fromDoor = source.Doors.Single(item => item.CorridorId == corridor.Id && item.RoomId == connection.FromRoomId);
            var toDoor = source.Doors.Single(item => item.CorridorId == corridor.Id && item.RoomId == connection.ToRoomId);
            if (!TryOutwardNormal(source.Rooms.Single(item => item.Id == connection.FromRoomId), fromDoor, out var fromX, out var fromY)
                || !TryOutwardNormal(source.Rooms.Single(item => item.Id == connection.ToRoomId), toDoor, out var toX, out var toY)) continue;
            var start = new PointHalfCm(fromDoor.A.X + fromDoor.B.X, fromDoor.A.Y + fromDoor.B.Y);
            var end = new PointHalfCm(toDoor.A.X + toDoor.B.X, toDoor.A.Y + toDoor.B.Y);
            var deltaX = (long)end.X2 - start.X2;
            var deltaY = (long)end.Y2 - start.Y2;
            if ((deltaX == 0) == (deltaY == 0)) continue;
            var directionX = Math.Sign(deltaX);
            var directionY = Math.Sign(deltaY);
            if (directionX * fromX + directionY * fromY <= 0 || directionX * toX + directionY * toY >= 0) continue;
            if (deltaX != 0 && (fromY != 0 || toY != 0) || deltaY != 0 && (fromX != 0 || toX != 0)) continue;
            var distance = Math.Abs(deltaX != 0 ? deltaX : deltaY);
            if (distance < 800) continue;

            var lead = (int)Math.Min(400, Math.Max(100, distance / 4));
            var knotTangent = (int)Math.Max(100, distance / 4);
            var midpointX = checked((int)(start.X2 + deltaX / 2));
            var midpointY = checked((int)(start.Y2 + deltaY / 2));
            foreach (var bow in new[] { 300, -300, 600, -600, 900, -900 })
            {
                var knot = deltaX != 0
                    ? new PointHalfCm(midpointX, checked(midpointY + bow))
                    : new PointHalfCm(checked(midpointX + bow), midpointY);
                var tangentX = directionX * lead;
                var tangentY = directionY * lead;
                var knotX = directionX * knotTangent;
                var knotY = directionY * knotTangent;
                var spans = new[]
                {
                    new CubicBezierSegment(start,
                        new PointHalfCm(start.X2 + tangentX, start.Y2 + tangentY),
                        new PointHalfCm(knot.X2 - knotX, knot.Y2 - knotY), knot),
                    new CubicBezierSegment(knot,
                        new PointHalfCm(knot.X2 + knotX, knot.Y2 + knotY),
                        new PointHalfCm(end.X2 - tangentX, end.Y2 - tangentY), end)
                };
                var preview = EditorCommandPreview.Apply(source,
                    new SetSplineCorridorRouteCommand(connection.Id, spans));
                if (preview.Success && preview.Value != null) return (preview.Value, connection.Id);
            }
        }
        throw new InvalidOperationException("No valid bounded spline route fits the generated UI test source.");
    }

    public static (DungeonDocument Document, string ConnectionId) CreateSplineConvertibleDocument(bool manualRoute = false)
    {
        var codec = new ProjectJsonCodec();
        var projects = new StudioProjectService(codec);
        var pack = LoadPack();
        for (var seed = 42; seed < 50; seed++)
        {
            var generated = projects.Generate(seed, pack);
            if (!generated.Success || generated.Value == null) continue;
            var source = generated.Value;
            foreach (var connection in source.Connections.OrderBy(item => item.Id, StringComparer.Ordinal))
            {
                var routeSource = source;
                if (manualRoute)
                {
                    var corridor = source.Corridors.Single(item => item.ConnectionId == connection.Id);
                    var manual = EditorCommandPreview.Apply(source,
                        new SetCorridorRouteCommand(connection.Id, corridor.Route.Bends));
                    if (!manual.Success || manual.Value == null) continue;
                    routeSource = manual.Value;
                }
                if (!SplineRouteGeometry.TryCreateInitialRoute(routeSource, connection, out var segments, out _)) continue;
                var candidate = EditorCommandPreview.Apply(routeSource,
                    new SetSplineCorridorRouteCommand(connection.Id, segments));
                if (candidate.Success) return (routeSource, connection.Id);
            }
        }
        throw new InvalidOperationException("No generated orthogonal passage accepts the deterministic spline seed.");
    }

    private static bool TryOutwardNormal(RoomModel room, DoorModel door, out long normalX, out long normalY)
    {
        for (var index = 0; index < room.Polygon.Vertices.Count; index++)
        {
            var a = room.Polygon.Vertices[index];
            var b = room.Polygon.Vertices[(index + 1) % room.Polygon.Vertices.Count];
            if (PolygonGeometry.Cross(a, b, door.A) != 0 || PolygonGeometry.Cross(a, b, door.B) != 0
                || !PolygonGeometry.OnSegment(a, b, door.A) || !PolygonGeometry.OnSegment(a, b, door.B)) continue;
            normalX = (long)b.Y - a.Y;
            normalY = (long)a.X - b.X;
            return true;
        }
        normalX = 0;
        normalY = 0;
        return false;
    }

    public static async Task ExecuteAsync(ICommand command)
    {
        if (command is AsyncCommand asyncCommand)
            await asyncCommand.ExecuteAsync();
        else
            command.Execute(null);
    }

    public static string CreateTempDirectory() => Path.Combine(Path.GetTempPath(), "DungeonStudio-Tests-" + Guid.NewGuid().ToString("N"));
}

internal sealed class FakePicker : IProjectFilePicker
{
    public string? OpenPath { get; set; }
    public string? SavePath { get; set; }
    public int OpenCalls { get; private set; }
    public int SaveCalls { get; private set; }
    public string? LastSuggestedFileName { get; private set; }

    public Task<string?> PickOpenPathAsync()
    {
        OpenCalls++;
        return Task.FromResult(OpenPath);
    }

    public Task<string?> PickSavePathAsync(string suggestedFileName)
    {
        SaveCalls++;
        LastSuggestedFileName = suggestedFileName;
        return Task.FromResult(SavePath);
    }
}

internal sealed class FakeEditorActionPrompt : IEditorActionPrompt
{
    public bool Confirm { get; set; }
    public int Calls { get; private set; }
    public string? LastRoomLabel { get; private set; }
    public int LastIncidentConnectionCount { get; private set; }

    public Task<bool> ConfirmDeleteRoomAsync(string roomLabel, int incidentConnectionCount)
    {
        Calls++;
        LastRoomLabel = roomLabel;
        LastIncidentConnectionCount = incidentConnectionCount;
        return Task.FromResult(Confirm);
    }
}

internal sealed class FakeRecentProjectsStore : IRecentProjectsStore
{
    private readonly List<RecentProjectEntry> _entries = new();
    private long _sequence;

    public FakeRecentProjectsStore(IEnumerable<RecentProjectEntry>? entries = null)
    {
        if (entries != null) _entries.AddRange(entries);
        _sequence = _entries.Count;
    }

    public IReadOnlyList<RecentProjectEntry> Load() => _entries.OrderByDescending(entry => entry.LastActivityUtc)
        .ThenBy(entry => entry.Path, StringComparer.OrdinalIgnoreCase).ToArray();

    public void RecordSuccessfulActivity(string path)
    {
        var fullPath = Path.GetFullPath(path);
        _entries.RemoveAll(entry => string.Equals(Path.GetFullPath(entry.Path), fullPath, StringComparison.OrdinalIgnoreCase));
        _entries.Add(new RecentProjectEntry(fullPath, DateTimeOffset.UnixEpoch.AddTicks(++_sequence)));
    }

    public void Clear() => _entries.Clear();
}

internal sealed class FakePrompt : IUnsavedChangesPrompt
{
    public ReplaceProjectChoice Choice { get; set; } = ReplaceProjectChoice.Cancel;
    public int Calls { get; private set; }

    public Task<ReplaceProjectChoice> ConfirmReplaceAsync()
    {
        Calls++;
        return Task.FromResult(Choice);
    }
}

internal sealed class TempDirectory : IDisposable
{
    public string Path { get; } = TestSupport.CreateTempDirectory();

    public TempDirectory() => Directory.CreateDirectory(Path);

    public void Dispose()
    {
        if (Directory.Exists(Path)) Directory.Delete(Path, recursive: true);
    }
}
