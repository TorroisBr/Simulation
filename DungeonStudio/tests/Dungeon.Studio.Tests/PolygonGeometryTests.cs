using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Unit")]
public sealed class PolygonGeometryTests
{
    [Test]
    public void Normalize_CanonicalizesWindingStartAndRedundantCollinearVertices()
    {
        var polygon = PolygonGeometry.Normalize(new[]
        {
            new PointCm(500, 500), new PointCm(0, 500), new PointCm(0, 250),
            new PointCm(0, 0), new PointCm(500, 0), new PointCm(500, 500)
        });

        Assert.That(polygon.Vertices, Is.EqualTo(new[]
        {
            new PointCm(0, 0), new PointCm(500, 0), new PointCm(500, 500), new PointCm(0, 500)
        }));
        Assert.That(PolygonGeometry.IsCanonical(polygon), Is.True);
        Assert.That(PolygonGeometry.SignedAreaTwice(polygon.Vertices), Is.EqualTo(500_000));
    }

    [TestCase(new[] { 0, 0, 500, 500, 0, 500, 500, 0 })]
    [TestCase(new[] { 0, 0, 500, 0, 200, 0, 500, 500 })]
    public void IsSimple_RejectsSelfIntersectionAndBacktracking(int[] coordinates)
    {
        var points = Enumerable.Range(0, coordinates.Length / 2)
            .Select(index => new PointCm(coordinates[index * 2], coordinates[index * 2 + 1]));
        Assert.That(PolygonGeometry.IsSimple(new PolygonCm(points)), Is.False);
    }

    [Test]
    public void PolygonPredicates_DistinguishContainmentAndBoundaryTouch()
    {
        var outer = PolygonGeometry.Normalize(new[]
        {
            new PointCm(0, 0), new PointCm(1000, 0), new PointCm(1000, 1000), new PointCm(0, 1000)
        });
        var inner = PolygonGeometry.Normalize(new[]
        {
            new PointCm(100, 100), new PointCm(200, 100), new PointCm(200, 200), new PointCm(100, 200)
        });
        var touching = PolygonGeometry.Normalize(new[]
        {
            new PointCm(1000, 200), new PointCm(1200, 200), new PointCm(1200, 400), new PointCm(1000, 400)
        });

        Assert.That(PolygonGeometry.PointLocation(outer, new PointCm(500, 500)), Is.EqualTo(1));
        Assert.That(PolygonGeometry.PolygonsTouchOrOverlap(outer, inner), Is.True);
        Assert.That(PolygonGeometry.PolygonsTouchOrOverlap(outer, touching), Is.True);
    }

    [Test]
    public void DoorPortal_AllowsRoomInteriorOpeningAndCompleteCorridorEnd()
    {
        var room = PolygonGeometry.Normalize(new[]
        {
            new PointCm(0, 0), new PointCm(500, 0), new PointCm(500, 500), new PointCm(0, 500)
        });
        var corridor = PolygonGeometry.Normalize(new[]
        {
            new PointCm(500, 150), new PointCm(1000, 150), new PointCm(1000, 350), new PointCm(500, 350)
        });
        var a = new PointCm(500, 150);
        var b = new PointCm(500, 350);

        Assert.That(PolygonGeometry.DoorSegmentMatchesBoundaryPair(room, corridor, a, b), Is.True);
        Assert.That(PolygonGeometry.PolygonIntersectionsStayWithinSegment(room, corridor, a, b), Is.True);
    }

    [Test]
    public void V2Validator_AcceptsGeneratedV1DocumentPromotedWithoutGeometryChanges()
    {
        var projects = new StudioProjectService(new ProjectJsonCodec());
        var generated = projects.Generate(42, TestSupport.LoadPack());
        Assert.That(generated.Success, Is.True, string.Join(Environment.NewLine, generated.Diagnostics));
        var original = generated.Value!;
        var promoted = original.WithEditingState(original.Rooms, original.EntryRoomId, original.ExitRoomId,
            original.Connections, original.Corridors, original.Doors, 2, "simple-polygon-single-floor/v1", DungeonDocumentState.Validated);

        var diagnostics = DungeonValidator.Validate(promoted);
        Assert.That(diagnostics, Is.Empty, string.Join(Environment.NewLine, diagnostics));
        Assert.That(promoted.Origin.GenerationResultDigest, Is.EqualTo(original.Origin.GenerationResultDigest));
    }
}
