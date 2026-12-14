using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Integration")]
public sealed class NetworkDungeonGenerationTests
{
    private static readonly ProjectJsonCodec Codec = new();

    [TestCase(DungeonGenerationProfile.Branching)]
    [TestCase(DungeonGenerationProfile.Looped)]
    public void Profile_IsDeterministicPhysicallyConnectedAndMeetsItsTopologyGuarantee(DungeonGenerationProfile profile)
    {
        var pack = TestSupport.LoadPack();
        var service = new StudioProjectService(Codec);
        var canonicalOutputs = new HashSet<string>(StringComparer.Ordinal);
        var roomLayouts = new HashSet<string>(StringComparer.Ordinal);
        var polygonRouteSeeds = new List<long>();

        for (var seed = -20; seed <= 20; seed++)
        {
            var first = service.Generate(seed, pack, profile);
            var second = service.Generate(seed, pack, profile);
            Assert.That(first.Success, Is.True, $"seed {seed}: {string.Join("; ", first.Diagnostics)}");
            Assert.That(first.Value, Is.Not.Null);
            Assert.That(second.Success, Is.True, $"repeat seed {seed}: {string.Join("; ", second.Diagnostics)}");

            var document = first.Value!;
            Assert.That(DungeonValidator.Validate(document), Is.Empty, $"seed {seed} physical validation");
            Assert.That(document.Origin.GeneratorId, Is.EqualTo(NetworkDungeonGenerator.GeneratorId(profile)));
            Assert.That(document.Origin.GeneratorVersion, Is.EqualTo(NetworkDungeonGenerator.GeneratorVersion));
            Assert.That(document.Rooms.Count, Is.InRange(NetworkDungeonGenerator.MinimumRooms, NetworkDungeonGenerator.MaximumRooms));
            Assert.That(document.Rooms.Count(room => room.Role == RoomRole.Entrance), Is.EqualTo(1));
            Assert.That(document.Rooms.Count(room => room.Role == RoomRole.Exit), Is.EqualTo(1));
            Assert.That(AllRoomsReachable(document), Is.True, $"seed {seed} logical and physical passage graph");
            Assert.That(document.Connections.Count, Is.EqualTo(profile == DungeonGenerationProfile.Looped
                ? document.Rooms.Count : document.Rooms.Count - 1), $"seed {seed} edge count");
            Assert.That(document.Corridors.Count, Is.EqualTo(document.Connections.Count));
            Assert.That(document.Doors.Count, Is.EqualTo(document.Connections.Count * 2));
            Assert.That(document.SchemaVersion, Is.AnyOf(1, 2), $"seed {seed} uses a supported project schema");
            Assert.That(document.GeometryProfile, Is.EqualTo(document.SchemaVersion == 1
                ? "rectangular-single-floor/v1" : "simple-polygon-single-floor/v1"));
            if (document.SchemaVersion == 2)
            {
                polygonRouteSeeds.Add(seed);
                Assert.That(document.Corridors.Any(corridor => corridor.Polygon.Vertices.Count > 4), Is.True,
                    $"seed {seed} contains an orthogonal fallback polygon");
            }

            if (profile == DungeonGenerationProfile.Branching)
            {
                Assert.That(MaximumDegree(document), Is.GreaterThanOrEqualTo(3), $"seed {seed} must contain a branch");
            }
            else
            {
                Assert.That(document.Connections.Count - document.Rooms.Count + 1, Is.EqualTo(1),
                    $"seed {seed} has exactly one cycle");
            }

            var bytes = Codec.WriteCanonical(document);
            Assert.That(bytes, Is.EqualTo(Codec.WriteCanonical(second.Value!)), $"seed {seed} repeat canonical bytes");
            canonicalOutputs.Add(Convert.ToHexString(DeterministicEncoding.HashRaw(bytes)));
            roomLayouts.Add(string.Join("|", document.Rooms.OrderBy(room => room.Id, StringComparer.Ordinal)
                .Select(room => string.Join(";", room.Polygon.Vertices.Select(point => point.X + "," + point.Y)))));
        }

        Assert.That(canonicalOutputs.Count, Is.EqualTo(41), "each seed produces a distinct authoritative document");
        Assert.That(roomLayouts.Count, Is.GreaterThan(30), "different seeds vary room placement and dimensions");
        var expectedPolygonSeeds = profile == DungeonGenerationProfile.Branching
            ? new long[] { -9 } : new long[] { -13, -2 };
        Assert.That(polygonRouteSeeds, Is.EqualTo(expectedPolygonSeeds),
            "fixed seeds exercise deterministic orthogonal fallback and schema 2 promotion");
    }

    [TestCase(DungeonGenerationProfile.Branching, -10L, 1)]
    [TestCase(DungeonGenerationProfile.Looped, -9L, 1)]
    [TestCase(DungeonGenerationProfile.Branching, -9L, 2)]
    [TestCase(DungeonGenerationProfile.Looped, -2L, 2)]
    public void GeneratedProfile_RoundTripsRegeneratesAndRemainsEditable(DungeonGenerationProfile profile,
        long seed, int expectedSchemaVersion)
    {
        var pack = TestSupport.LoadPack();
        var service = new StudioProjectService(Codec);
        var generated = service.Generate(seed, pack, profile);
        Assert.That(generated.Success, Is.True, string.Join(Environment.NewLine, generated.Diagnostics));
        var document = generated.Value!;
        Assert.That(document.SchemaVersion, Is.EqualTo(expectedSchemaVersion));
        var bytes = service.SaveBytes(document);
        var reopened = service.Read(bytes);

        Assert.That(reopened.Success, Is.True, string.Join(Environment.NewLine, reopened.Diagnostics));
        Assert.That(Codec.WriteCanonical(reopened.Value!), Is.EqualTo(bytes));
        Assert.That(reopened.Value!.Origin.GeneratorId, Is.EqualTo(document.Origin.GeneratorId));
        Assert.That(reopened.Value.Rooms.Select(room => room.Id), Is.EqualTo(document.Rooms.Select(room => room.Id)));
        Assert.That(reopened.Value.Connections.Select(connection => (connection.Id, connection.FromRoomId, connection.ToRoomId)),
            Is.EqualTo(document.Connections.Select(connection => (connection.Id, connection.FromRoomId, connection.ToRoomId))));
        Assert.That(reopened.Value.Corridors.Select(corridor => Geometry(corridor.Polygon)),
            Is.EqualTo(document.Corridors.Select(corridor => Geometry(corridor.Polygon))));
        Assert.That(service.AssessCompatibility(reopened.Value, pack).CanRegenerate, Is.True);

        var regenerated = service.Regenerate(reopened.Value, pack);
        Assert.That(regenerated.Success, Is.True, string.Join(Environment.NewLine, regenerated.Diagnostics));
        Assert.That(Codec.WriteCanonical(regenerated.Value!), Is.EqualTo(bytes));

        var session = new EditorSession(Codec);
        Assert.That(session.Replace(0, reopened.Value, asSaved: true).Success, Is.True);
        var room = reopened.Value.Rooms.First(candidate => candidate.Role == RoomRole.Room);
        var moveTarget = reopened.Value.Rooms.Where(candidate => candidate.Role == RoomRole.Room)
            .OrderBy(candidate => reopened.Value.Connections.Count(connection =>
                connection.FromRoomId == candidate.Id || connection.ToRoomId == candidate.Id))
            .ThenBy(candidate => candidate.Id, StringComparer.Ordinal).First();
        var originalGeometry = Geometry(moveTarget.Polygon);
        var moved = session.Apply(session.Snapshot.Revision, new MoveRoomCommand(moveTarget.Id, 100, 50));
        Assert.That(moved.Success, Is.True, string.Join(Environment.NewLine, moved.Diagnostics));
        Assert.That(DungeonValidator.Validate(session.Snapshot.Document!), Is.Empty);
        Assert.That(Geometry(session.Snapshot.Document!.Rooms.Single(candidate => candidate.Id == moveTarget.Id).Polygon),
            Is.Not.EqualTo(originalGeometry));
        Assert.That(session.Undo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(Geometry(session.Snapshot.Document!.Rooms.Single(candidate => candidate.Id == moveTarget.Id).Polygon),
            Is.EqualTo(originalGeometry));
        Assert.That(session.Redo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(DungeonValidator.Validate(session.Snapshot.Document!), Is.Empty);
        Assert.That(session.Undo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(session.Snapshot.IsDirty, Is.False);

        var edit = session.Apply(session.Snapshot.Revision, new EditRoomLabelCommand(room.Id, "Slice Three Test"));
        Assert.That(edit.Success, Is.True, string.Join(Environment.NewLine, edit.Diagnostics));
        Assert.That(session.Snapshot.IsDirty, Is.True);
        Assert.That(session.Undo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(session.Snapshot.IsDirty, Is.False);
        Assert.That(session.Redo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(session.Snapshot.Document!.Rooms.Single(candidate => candidate.Id == room.Id).DisplayLabel,
            Is.EqualTo("Slice Three Test"));
    }

    [Test]
    public void DirectRouteSelection_SkipsBoundaryContactWithUnrelatedRooms()
    {
        var roomA = TestRoom("source", Rectangle(0, 0, 1_000, 1_000));
        var roomB = TestRoom("target", Rectangle(3_000, 0, 4_000, 1_000));
        var candidates = DirectPassageRouter.FindCandidates(roomA, roomB);
        var boundaryCandidate = candidates[0];
        var boundary = Bounds(boundaryCandidate.CorridorPolygon);
        var unrelatedRoom = TestRoom("unrelated", Rectangle(1_500, boundary.MaxY, 2_500, boundary.MaxY + 400));
        var clearCandidate = candidates.First(candidate =>
        {
            var routeBounds = Bounds(candidate.CorridorPolygon);
            return !TouchesOrOverlaps(routeBounds, Bounds(unrelatedRoom.Polygon))
                && !InteriorsOverlap(routeBounds, Bounds(roomA.Polygon))
                && !InteriorsOverlap(routeBounds, Bounds(roomB.Polygon));
        });

        Assert.That(TouchesOrOverlaps(boundary, Bounds(unrelatedRoom.Polygon)), Is.True,
            "fixture must make the first direct route touch the unrelated room boundary");
        Assert.That(InteriorsOverlap(boundary, Bounds(unrelatedRoom.Polygon)), Is.False,
            "fixture must isolate boundary contact from room-interior overlap");
        Assert.That(Geometry(boundaryCandidate.CorridorPolygon), Is.Not.EqualTo(Geometry(clearCandidate.CorridorPolygon)));

        var selected = NetworkDungeonGenerator.SelectClearDirectRoute(new[] { boundaryCandidate, clearCandidate },
            new[] { roomA, roomB, unrelatedRoom }, roomA.Id, roomB.Id, Array.Empty<CorridorModel>(), startIndex: 0);

        Assert.That(selected, Is.SameAs(clearCandidate),
            "the production selector must reject boundary contact and continue to a valid deterministic alternative");

        var priorCorridor = new CorridorModel("prior", "prior-connection", "floor",
            Rectangle(1_500, boundary.MaxY, 2_500, boundary.MaxY + 400));
        var selectedAroundPriorCorridor = NetworkDungeonGenerator.SelectClearDirectRoute(
            new[] { boundaryCandidate, clearCandidate }, new[] { roomA, roomB }, roomA.Id, roomB.Id,
            new[] { priorCorridor }, startIndex: 0);
        Assert.That(selectedAroundPriorCorridor, Is.SameAs(clearCandidate),
            "the production selector must reject a direct candidate that touches an existing passage");
    }

    private static RoomModel TestRoom(string id, PolygonCm polygon) => new(id, "floor", polygon, RoomRole.Room,
        null, "test-room", new RoomContent(id, Array.Empty<string>()), null);

    private static PolygonCm Rectangle(int minX, int minY, int maxX, int maxY) => new(new[]
    {
        new PointCm(minX, minY), new PointCm(maxX, minY), new PointCm(maxX, maxY), new PointCm(minX, maxY)
    });

    [TestCase(-21L)]
    [TestCase(46L)]
    public void BoundedRouteExhaustion_IsDeterministicAndReturnsNoPartialDocument(long seed)
    {
        var pack = TestSupport.LoadPack();
        var service = new StudioProjectService(Codec);
        var first = service.Generate(seed, pack, DungeonGenerationProfile.Branching);
        var repeated = service.Generate(seed, pack, DungeonGenerationProfile.Branching);

        Assert.That(first.Success, Is.False);
        Assert.That(first.Value, Is.Null);
        Assert.That(first.Diagnostics.Select(diagnostic => (diagnostic.Code, diagnostic.Path, diagnostic.Message)),
            Is.EqualTo(repeated.Diagnostics.Select(diagnostic => (diagnostic.Code, diagnostic.Path, diagnostic.Message))));
        Assert.That(first.Diagnostics, Has.Some.Matches<Diagnostic>(diagnostic => diagnostic.Code == "generation.route-unavailable"));
    }

    [TestCase(DungeonGenerationProfile.Branching)]
    [TestCase(DungeonGenerationProfile.Looped)]
    public void SpatialProfile_IsDeterministicValidVariedAndUsesPolygonRoomArchetypes(DungeonGenerationProfile profile)
    {
        var pack = TestSupport.LoadPack();
        var service = new StudioProjectService(Codec);
        var digests = new HashSet<string>(StringComparer.Ordinal);
        var layouts = new HashSet<string>(StringComparer.Ordinal);
        var hasL = false;
        var hasT = false;
        var hasLargeHall = false;

        for (var seed = 0; seed < 8; seed++)
        {
            var generated = service.GenerateSpatial(seed, pack, profile);
            var repeated = service.GenerateSpatial(seed, pack, profile);
            Assert.That(generated.Success, Is.True, $"{profile} seed {seed}: {string.Join("; ", generated.Diagnostics)}");
            Assert.That(repeated.Success, Is.True, $"repeat {profile} seed {seed}: {string.Join("; ", repeated.Diagnostics)}");
            var document = generated.Value!;
            Assert.That(document.Origin.GeneratorId, Is.EqualTo(SpatialNetworkDungeonGenerator.GeneratorId(profile)));
            Assert.That(document.Origin.GeneratorVersion, Is.EqualTo(SpatialNetworkDungeonGenerator.GeneratorVersion));
            Assert.That(document.SchemaVersion, Is.EqualTo(2));
            Assert.That(document.GeometryProfile, Is.EqualTo("simple-polygon-single-floor/v1"));
            Assert.That(DungeonValidator.Validate(document), Is.Empty, $"{profile} seed {seed} physical validation");
            Assert.That(document.Connections.Count, Is.EqualTo(document.Rooms.Count - 1
                + (profile == DungeonGenerationProfile.Looped ? 1 : 0)));
            Assert.That(AllRoomsReachable(document), Is.True, $"{profile} seed {seed} physical connectivity");
            Assert.That(document.Corridors.Count, Is.EqualTo(document.Connections.Count));
            Assert.That(document.Doors.Count, Is.EqualTo(document.Connections.Count * 2));
            Assert.That(document.Rooms.All(room => PolygonGeometry.IsCanonical(room.Polygon)
                && PolygonGeometry.IsSimple(room.Polygon)), Is.True, $"{profile} seed {seed} simple canonical rooms");
            Assert.That(document.Doors.All(door => PolygonGeometry.DoorSegmentMatchesBoundaryPair(
                document.Rooms.Single(room => room.Id == door.RoomId).Polygon,
                document.Corridors.Single(corridor => corridor.Id == door.CorridorId).Polygon, door.A, door.B)), Is.True);
            if (profile == DungeonGenerationProfile.Branching)
                Assert.That(MaximumDegree(document), Is.GreaterThanOrEqualTo(3));
            else
                Assert.That(document.Connections.Count - document.Rooms.Count + 1, Is.EqualTo(1));

            foreach (var room in document.Rooms)
            {
                hasL |= room.Polygon.Vertices.Count == 6;
                hasT |= room.Polygon.Vertices.Count == 8;
                var bounds = Bounds(room.Polygon);
                hasLargeHall |= room.Polygon.Vertices.Count == 4
                    && (long)(bounds.MaxX - bounds.MinX) * (bounds.MaxY - bounds.MinY) >= 1_500_000;
            }

            var bytes = Codec.WriteCanonical(document);
            Assert.That(bytes, Is.EqualTo(Codec.WriteCanonical(repeated.Value!)), $"{profile} seed {seed} deterministic bytes");
            digests.Add(Convert.ToHexString(DeterministicEncoding.HashRaw(bytes)));
            layouts.Add(string.Join("|", document.Rooms.OrderBy(room => room.Id, StringComparer.Ordinal)
                .Select(room => string.Join(";", room.Polygon.Vertices.Select(point => point.X + "," + point.Y)))));
        }

        Assert.That(digests.Count, Is.EqualTo(8));
        Assert.That(layouts.Count, Is.EqualTo(8));
        Assert.That(hasL, Is.True, "seed corpus includes L-shaped chambers");
        Assert.That(hasT, Is.True, "seed corpus includes T-shaped halls");
        Assert.That(hasLargeHall, Is.True, "seed corpus includes rooms larger than the standard chamber");
    }

    [TestCase(DungeonGenerationProfile.Branching)]
    [TestCase(DungeonGenerationProfile.Looped)]
    public void SpatialProfile_SaveReloadRegenerateAndPolygonRoomEditingRemainCompatible(DungeonGenerationProfile profile)
    {
        var pack = TestSupport.LoadPack();
        var service = new StudioProjectService(Codec);
        var generated = service.GenerateSpatial(42, pack, profile);
        Assert.That(generated.Success, Is.True, string.Join(Environment.NewLine, generated.Diagnostics));
        var document = generated.Value!;
        var bytes = service.SaveBytes(document);
        var reopened = service.Read(bytes);
        Assert.That(reopened.Success, Is.True, string.Join(Environment.NewLine, reopened.Diagnostics));
        Assert.That(Codec.WriteCanonical(reopened.Value!), Is.EqualTo(bytes));
        Assert.That(service.AssessCompatibility(reopened.Value!, pack).CanRegenerate, Is.True);
        var regenerated = service.Regenerate(reopened.Value!, pack);
        Assert.That(regenerated.Success, Is.True, string.Join(Environment.NewLine, regenerated.Diagnostics));
        Assert.That(Codec.WriteCanonical(regenerated.Value!), Is.EqualTo(bytes));

        var irregularRooms = document.Rooms.Where(room => room.Polygon.Vertices.Count is 6 or 8)
            .OrderBy(room => document.Connections.Count(connection => connection.FromRoomId == room.Id || connection.ToRoomId == room.Id))
            .ThenBy(room => room.Id, StringComparer.Ordinal).ToArray();
        Assert.That(irregularRooms, Is.Not.Empty, "seed 42 must include irregular rooms");
        var scene = DungeonSceneBuilder.Build(document);
        Assert.That(irregularRooms.All(irregular => scene.Fills.Any(fill => fill.OwnerId == irregular.Id
            && fill.Points.Count == irregular.Polygon.Vertices.Count)), Is.True);
        Assert.That(scene.Labels.All(label => PolygonGeometry.PointLocation(
            document.Rooms.Single(room => room.Id == label.RoomId).Polygon, label.Center) == 1), Is.True,
            "room labels, including concave polygon rooms, must remain inside their room");
        Assert.That(scene.Labels.All(label => label.MaximumWidthCm > 0), Is.True);

        var editedSession = irregularRooms.Select(irregular => TryEditUnoccupiedVertex(document, irregular,
            document.Doors.Where(door => door.RoomId == irregular.Id).ToArray())).FirstOrDefault(session => session != null);
        Assert.That(editedSession, Is.Not.Null, "an unoccupied L/T vertex remains available to polygon editing");
        Assert.That(DungeonValidator.Validate(editedSession!.Snapshot.Document!), Is.Empty);
        Assert.That(editedSession.Snapshot.IsDirty, Is.True);
        Assert.That(editedSession.Undo(editedSession.Snapshot.Revision).Success, Is.True);
        Assert.That(editedSession.Snapshot.IsDirty, Is.False);
        Assert.That(Codec.WriteCanonical(editedSession.Snapshot.Document!), Is.EqualTo(bytes));
        Assert.That(editedSession.Redo(editedSession.Snapshot.Revision).Success, Is.True);
        Assert.That(DungeonValidator.Validate(editedSession.Snapshot.Document!), Is.Empty);
    }

    private static EditorSession? TryEditUnoccupiedVertex(DungeonDocument document, RoomModel room,
        IReadOnlyList<DoorModel> doors)
    {
        for (var index = 0; index < room.Polygon.Vertices.Count; index++)
        {
            var previous = room.Polygon.Vertices[(index + room.Polygon.Vertices.Count - 1) % room.Polygon.Vertices.Count];
            var point = room.Polygon.Vertices[index];
            var next = room.Polygon.Vertices[(index + 1) % room.Polygon.Vertices.Count];
            var edgeHasDoor = doors.Any(door =>
                PolygonGeometry.OnSegment(previous, point, door.A) && PolygonGeometry.OnSegment(previous, point, door.B)
                || PolygonGeometry.OnSegment(point, next, door.A) && PolygonGeometry.OnSegment(point, next, door.B));
            if (edgeHasDoor) continue;

            foreach (var delta in new[] { (X: -50, Y: -50), (X: -50, Y: 50), (X: 50, Y: -50), (X: 50, Y: 50) })
            {
                var vertices = room.Polygon.Vertices.ToArray();
                vertices[index] = new PointCm(point.X + delta.X, point.Y + delta.Y);
                PolygonCm edited;
                try { edited = PolygonGeometry.Normalize(vertices); }
                catch (ArgumentException) { continue; }
                if (!PolygonGeometry.IsSimple(edited)) continue;
                var session = new EditorSession(Codec);
                if (!session.Replace(0, document, asSaved: true).Success) continue;
                var edit = session.Apply(session.Snapshot.Revision, new EditRoomVerticesCommand(room.Id, edited));
                if (edit.Success) return session;
            }
        }
        return null;
    }

    private static bool AllRoomsReachable(DungeonDocument document)
    {
        var adjacency = document.Rooms.ToDictionary(room => room.Id, _ => new List<string>(), StringComparer.Ordinal);
        foreach (var connection in document.Connections)
        {
            adjacency[connection.FromRoomId].Add(connection.ToRoomId);
            adjacency[connection.ToRoomId].Add(connection.FromRoomId);
        }
        var reached = new HashSet<string>(StringComparer.Ordinal) { document.EntryRoomId };
        var queue = new Queue<string>();
        queue.Enqueue(document.EntryRoomId);
        while (queue.Count > 0)
            foreach (var next in adjacency[queue.Dequeue()])
                if (reached.Add(next)) queue.Enqueue(next);
        return reached.Count == document.Rooms.Count && reached.Contains(document.ExitRoomId);
    }

    private static int MaximumDegree(DungeonDocument document) => document.Rooms.Max(room => document.Connections.Count(connection =>
        connection.FromRoomId == room.Id || connection.ToRoomId == room.Id));

    private static (int MinX, int MinY, int MaxX, int MaxY) Bounds(PolygonCm polygon) =>
        (polygon.Vertices.Min(point => point.X), polygon.Vertices.Min(point => point.Y),
            polygon.Vertices.Max(point => point.X), polygon.Vertices.Max(point => point.Y));

    private static bool InteriorsOverlap((int MinX, int MinY, int MaxX, int MaxY) left,
        (int MinX, int MinY, int MaxX, int MaxY) right) =>
        left.MinX < right.MaxX && left.MaxX > right.MinX && left.MinY < right.MaxY && left.MaxY > right.MinY;

    private static string Geometry(PolygonCm polygon) =>
        string.Join(";", polygon.Vertices.Select(point => point.X + "," + point.Y));

    private static bool TouchesOrOverlaps((int MinX, int MinY, int MaxX, int MaxY) left,
        (int MinX, int MinY, int MaxX, int MaxY) right) =>
        left.MinX <= right.MaxX && left.MaxX >= right.MinX && left.MinY <= right.MaxY && left.MaxY >= right.MinY;
}
