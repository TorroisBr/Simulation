using System.Security.Cryptography;
using System.Text.Json;
using Dungeon.Core;
using Dungeon.ProjectFiles;
using WorldAtlas.Desktop.Dungeon;

namespace WorldAtlas.Tests;

[TestFixture]
public sealed class DungeonDocumentReaderTests
{
    private static string FixtureDirectory =>
        Path.Combine(TestContext.CurrentContext.TestDirectory, "fixtures", "atlas-c");

    [Test]
    public void InventoryPreservesAllTwentyFixtureBytesAndViewerDispositions()
    {
        using var inventory = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(FixtureDirectory, "inventory.json")));
        var fixtures = inventory.RootElement.GetProperty("fixtures").EnumerateArray().ToArray();
        Assert.That(fixtures, Has.Length.EqualTo(20));
        Assert.That(fixtures.Count(item => item.GetProperty("disposition").GetString() == "accept"), Is.EqualTo(8));

        var reader = new DungeonDocumentReader();
        var codec = new ProjectJsonCodec();
        foreach (var fixture in fixtures)
        {
            var id = fixture.GetProperty("fixtureId").GetString()!;
            var bytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, $"{id}.dungeon.json"));
            Assert.That(bytes.Length, Is.EqualTo(fixture.GetProperty("bytes").GetInt32()), id);
            Assert.That(Hash(bytes), Is.EqualTo(fixture.GetProperty("sha256").GetString()), id);

            var strictResult = codec.ReadAndValidate(bytes);
            var strictAccepts = fixture.GetProperty("strictCodec").GetString() == "accept";
            Assert.That(strictResult.Success, Is.EqualTo(strictAccepts), $"strict codec: {id}");

            if (fixture.GetProperty("disposition").GetString() == "reject")
            {
                Assert.Throws<DungeonViewerOpenException>(() => reader.ReadBytes(bytes), id);
                continue;
            }

            var snapshot = reader.ReadBytes(bytes);
            var expected = fixture.GetProperty("scene");
            Assert.That(snapshot.Document.ProjectId, Is.EqualTo(fixture.GetProperty("document").GetProperty("ProjectId").GetString()), id);
            Assert.That(snapshot.Document.SchemaVersion, Is.EqualTo(fixture.GetProperty("schema").GetInt32()), id);
            Assert.That(snapshot.RawFileDigest, Is.EqualTo(fixture.GetProperty("sha256").GetString()), id);
            Assert.That(snapshot.CanonicalDigest, Is.EqualTo(fixture.GetProperty("canonicalSha256").GetString()), id);
            Assert.That(snapshot.Scene.Fills.Count(fill => !fill.IsCorridor), Is.EqualTo(expected.GetProperty("rooms").GetInt32()), id);
            Assert.That(snapshot.Scene.Fills.Count(fill => fill.IsCorridor), Is.EqualTo(expected.GetProperty("passages").GetInt32()), id);
            Assert.That(snapshot.Scene.Doors, Has.Count.EqualTo(expected.GetProperty("doors").GetInt32()), id);
            Assert.That(snapshot.Scene.SplineCenterlines, Has.Count.EqualTo(expected.GetProperty("splines").GetInt32()), id);
            Assert.That(snapshot.Scene.Walls, Has.Count.EqualTo(expected.GetProperty("walls").GetInt32()), id);
            Assert.That(snapshot.Scene.Labels, Has.Count.EqualTo(expected.GetProperty("labels").GetInt32()), id);
            Assert.That(snapshot.Scene.SplineCenterlines.All(path => path.HasReliableFootprint), Is.True, id);

            var expectedBounds = expected.GetProperty("bounds");
            Assert.That(snapshot.VisibleBounds.MinX, Is.EqualTo(expectedBounds.GetProperty("minX").GetDouble()), id);
            Assert.That(snapshot.VisibleBounds.MinY, Is.EqualTo(expectedBounds.GetProperty("minY").GetDouble()), id);
            Assert.That(snapshot.VisibleBounds.MaxX, Is.EqualTo(expectedBounds.GetProperty("maxX").GetDouble()), id);
            Assert.That(snapshot.VisibleBounds.MaxY, Is.EqualTo(expectedBounds.GetProperty("maxY").GetDouble()), id);

            foreach (var probe in expected.GetProperty("selections").EnumerateArray())
            {
                var x = probe.GetProperty("xCm").GetDouble();
                var y = probe.GetProperty("yCm").GetDouble();
                var actualRoom = SceneHitTest.RoomAt(snapshot.Scene, x, y);
                var actualKind = actualRoom is null ? "passage" : "room";
                var actualId = actualRoom ?? SceneHitTest.PassageCandidatesAt(snapshot.Scene, x, y, 0d).FirstOrDefault();
                Assert.That(actualKind, Is.EqualTo(probe.GetProperty("kind").GetString()), id);
                Assert.That(actualId, Is.EqualTo(probe.GetProperty("id").GetString()), id);
            }
        }
    }

    [Test]
    public void BoundedReadRejectsOversizeAndLengthChangesAndHonorsCancellation()
    {
        var oversize = new MemoryStream(new byte[DocumentLimits.MaxProjectBytes + 1]);
        var tooLarge = Assert.ThrowsAsync<DungeonViewerOpenException>(async () =>
            await DungeonDocumentReader.ReadStableSnapshotAsync(oversize, oversize.Length, () => oversize.Length));
        Assert.That(tooLarge!.Code, Is.EqualTo("project.size"));

        var grown = new MemoryStream([1, 2, 3, 4]);
        var growth = Assert.ThrowsAsync<DungeonViewerOpenException>(async () =>
            await DungeonDocumentReader.ReadStableSnapshotAsync(grown, grown.Length, () => grown.Length + 1));
        Assert.That(growth!.Code, Is.EqualTo("file.changed"));

        var shrunk = new MemoryStream([1, 2, 3, 4]);
        var shrink = Assert.ThrowsAsync<DungeonViewerOpenException>(async () =>
            await DungeonDocumentReader.ReadStableSnapshotAsync(shrunk, shrunk.Length + 1, () => shrunk.Length));
        Assert.That(shrink!.Code, Is.EqualTo("file.changed"));

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        var cancelled = Assert.ThrowsAsync<OperationCanceledException>(async () =>
            await DungeonDocumentReader.ReadStableSnapshotAsync(new MemoryStream([1]), 1, () => 1, cancellation.Token));
        Assert.That(cancelled, Is.Not.Null);
    }

    [Test]
    public void RejectedStageDoesNotReplaceCurrentPaneSnapshot()
    {
        var reader = new DungeonDocumentReader();
        var acceptedBytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, "golden-42.dungeon.json"));
        var current = reader.ReadBytes(acceptedBytes);
        var pane = new DungeonPaneViewModel();
        pane.SetSnapshot(current);

        var rejectedBytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, "conforming-draft.dungeon.json"));
        Assert.Throws<DungeonViewerOpenException>(() => reader.ReadBytes(rejectedBytes));
        Assert.That(pane.Snapshot, Is.SameAs(current));
    }

    [Test]
    public void IncompleteOrUnreliableBuilderOutputFailsClosed()
    {
        var splineBytes = File.ReadAllBytes(Path.Combine(FixtureDirectory, "spline-schema5.dungeon.json"));
        var validSnapshot = new DungeonDocumentReader().ReadBytes(splineBytes);
        var scene = validSnapshot.Scene;

        var missingRooms = new MapScene(
            scene.Background, scene.GridColor, [], scene.Walls, scene.Doors, scene.Labels,
            scene.MinX, scene.MinY, scene.MaxX, scene.MaxY, scene.GridSpacingCm,
            scene.CorridorPathHandles, scene.SplineControlHandles, scene.SplineAnchorPoints, scene.SplineCenterlines);
        var missingReader = new DungeonDocumentReader(_ => missingRooms);
        var missing = Assert.Throws<DungeonViewerOpenException>(() => missingReader.ReadBytes(splineBytes));
        Assert.That(missing!.Code, Is.EqualTo("scene.room-coverage"));

        var unreliablePaths = scene.SplineCenterlines.Select(path => new SplineCenterlinePath(
            path.ConnectionId, path.Points, hasReliableFootprint: false, path.IsApproximate,
            path.VisualWidthCm, path.VisualColor));
        var unreliable = new MapScene(
            scene.Background, scene.GridColor, scene.Fills, scene.Walls, scene.Doors, scene.Labels,
            scene.MinX, scene.MinY, scene.MaxX, scene.MaxY, scene.GridSpacingCm,
            scene.CorridorPathHandles, scene.SplineControlHandles, scene.SplineAnchorPoints, unreliablePaths);
        var unreliableReader = new DungeonDocumentReader(_ => unreliable);
        var splineFailure = Assert.Throws<DungeonViewerOpenException>(() => unreliableReader.ReadBytes(splineBytes));
        Assert.That(splineFailure!.Code, Is.EqualTo("scene.spline-footprint"));

        var missingWalls = new MapScene(
            scene.Background, scene.GridColor, scene.Fills, [], scene.Doors, scene.Labels,
            scene.MinX, scene.MinY, scene.MaxX, scene.MaxY, scene.GridSpacingCm,
            scene.CorridorPathHandles, scene.SplineControlHandles, scene.SplineAnchorPoints, scene.SplineCenterlines);
        var missingWallsReader = new DungeonDocumentReader(_ => missingWalls);
        var wallFailure = Assert.Throws<DungeonViewerOpenException>(() => missingWallsReader.ReadBytes(splineBytes));
        Assert.That(wallFailure!.Code, Is.EqualTo("scene.wall-coverage"));
    }

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
}
