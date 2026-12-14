using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture]
public sealed class SplineAuthoringContractTests
{
    [Test]
    public void DeleteUsesBestEffortRefitWhenShapeDeviationExceedsFiveCentimeters()
    {
        var knot = new PointHalfCm(2_000, 0);
        var source = new[]
        {
            new CubicBezierSegment(new PointHalfCm(0, 0), new PointHalfCm(0, 2_000),
                new PointHalfCm(2_000, 2_000), knot),
            new CubicBezierSegment(knot, new PointHalfCm(2_000, -2_000),
                new PointHalfCm(4_000, -2_000), new PointHalfCm(4_000, 0))
        };

        Assert.That(SplineRouteGeometry.TryDeleteAnchor(source, 1, out var result, out var error),
            Is.True, error);
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Start, Is.EqualTo(source[0].Start));
        Assert.That(result[0].End, Is.EqualTo(source[^1].End));
        Assert.That(MaximumSourceToRefitDeviationCm(source, result[0]), Is.GreaterThan(5),
            "The operation succeeds even though the best single-span refit changes the sampled route by over 5 cm.");

        var endpoints = new[] { source[0], source[1] };
        Assert.That(SplineRouteGeometry.TryDeleteAnchor(endpoints, 0, out _, out _), Is.False,
            "The first portal endpoint remains protected.");
        Assert.That(SplineRouteGeometry.TryDeleteAnchor(endpoints, 2, out _, out _), Is.False,
            "The last portal endpoint remains protected.");
    }

    [Test]
    public void InvalidPhysicalSplineEditIsSavedAsDraftAndOnlyPromotedAfterRepair()
    {
        var codec = new ProjectJsonCodec();
        var (source, connectionId) = TestSupport.CreateSplineDocument();
        var session = new EditorSession(codec);
        Assert.That(session.ReplaceForAuthoring(session.Snapshot.Revision, source, asSaved: true).Success, Is.True);

        var anchor = DungeonSceneBuilder.Build(source).SplineAnchorPoints.Single(item =>
            item.ConnectionId == connectionId && item.AnchorIndex == 1).Position;
        PointHalfCm invalidTarget = default;
        OperationResult<DungeonDocument>? invalidPreview = null;
        foreach (var target in new[]
        {
            new PointHalfCm(500_000, anchor.Y2), new PointHalfCm(-500_000, anchor.Y2),
            new PointHalfCm(anchor.X2, 500_000), new PointHalfCm(anchor.X2, -500_000),
            new PointHalfCm(250_000, anchor.Y2), new PointHalfCm(-250_000, anchor.Y2),
            new PointHalfCm(anchor.X2, 250_000), new PointHalfCm(anchor.X2, -250_000)
        })
        {
            var preview = EditorCommandPreview.ApplyForAuthoring(source,
                new MoveSplineAnchorCommand(connectionId, 1,
                    target.X2 - anchor.X2, target.Y2 - anchor.Y2));
            if (!preview.Success || preview.Value == null || DungeonValidator.Validate(preview.Value).Count == 0)
                continue;
            invalidTarget = target;
            invalidPreview = preview;
            break;
        }

        Assert.That(invalidPreview, Is.Not.Null,
            "A safe spline control can be authored even when it makes the physical passage invalid.");
        var firstEdit = invalidPreview!.Value!;
        Assert.That(firstEdit.SchemaVersion, Is.EqualTo(5));
        Assert.That(firstEdit.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        Assert.That(firstEdit.Origin, Is.EqualTo(source.Origin));
        Assert.That(firstEdit.ProjectId, Is.EqualTo(source.ProjectId));

        var legacyDraft = source.WithEditingState(source.Rooms, source.EntryRoomId, source.ExitRoomId,
            source.Connections, source.Corridors, source.Doors, source.SchemaVersion,
            source.GeometryProfile, DungeonDocumentState.Draft);
        var legacyDraftEdit = EditorCommandPreview.ApplyForAuthoring(legacyDraft,
            new MoveSplineAnchorCommand(connectionId, 1, 2, 0));
        Assert.That(legacyDraftEdit.Success, Is.True,
            "A physically valid legacy Draft is accepted and versioned on the first authoring command.");
        Assert.That(legacyDraftEdit.Value!.SchemaVersion, Is.EqualTo(5));
        Assert.That(legacyDraftEdit.Value.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));

        var applied = session.ApplyForAuthoring(session.Snapshot.Revision,
            new MoveSplineAnchorCommand(connectionId, 1,
                invalidTarget.X2 - anchor.X2, invalidTarget.Y2 - anchor.Y2));
        Assert.That(applied.Success, Is.True, string.Join(Environment.NewLine, applied.Diagnostics));
        var draft = applied.Value!.Document!;
        var draftBytes = codec.WriteAuthoringDocument(draft);
        Assert.That(codec.ReadForAuthoring(draftBytes).Success, Is.True);
        Assert.That(codec.ReadForAuthoring(draftBytes).Value!.ProjectId, Is.EqualTo(source.ProjectId));
        Assert.That(codec.ReadAndValidate(draftBytes).Success, Is.False,
            "Strict geometry loading refuses the physically invalid draft.");
        Assert.That(DungeonValidator.ValidateForSimulation(draft).Any(item => item.Code == "document.not-validated"), Is.True);

        var noOp = EditorCommandPreview.ApplyForAuthoring(source, new MoveSplineAnchorCommand(connectionId, 1, 0, 0));
        Assert.That(noOp.Success, Is.True);
        Assert.That(noOp.Value, Is.SameAs(source), "A no-op spline command does not transition schema 4 to a Draft.");

        Assert.That(session.Undo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(codec.WriteForEditor(session.Snapshot.Document!), Is.EqualTo(codec.WriteCanonical(source)));
        Assert.That(session.Redo(session.Snapshot.Revision).Success, Is.True);
        Assert.That(codec.WriteForEditor(session.Snapshot.Document!), Is.EqualTo(draftBytes),
            "Redo restores the exact versioned Draft and authored controls.");

        var repair = session.ApplyForAuthoring(session.Snapshot.Revision,
            new MoveSplineAnchorCommand(connectionId, 1,
                anchor.X2 - invalidTarget.X2, anchor.Y2 - invalidTarget.Y2));
        Assert.That(repair.Success, Is.True, string.Join(Environment.NewLine, repair.Diagnostics));
        Assert.That(DungeonValidator.ValidateForSimulation(repair.Value!.Document!), Is.Not.Empty,
            "A repaired Draft still requires explicit validation before simulation use.");
        var promoted = session.ValidateAndPromoteDraft(session.Snapshot.Revision);
        Assert.That(promoted.Success, Is.True, string.Join(Environment.NewLine, promoted.Diagnostics));
        Assert.That(promoted.Value!.Document!.SchemaVersion, Is.EqualTo(5));
        Assert.That(promoted.Value.Document.DocumentState, Is.EqualTo(DungeonDocumentState.Validated));
        Assert.That(DungeonValidator.ValidateForSimulation(promoted.Value.Document), Is.Empty);
    }

    [Test]
    public void SelfIntersectingSplineRemainsEditableAndNeverShowsItsCachedFootprint()
    {
        var codec = new ProjectJsonCodec();
        var (source, connectionId) = TestSupport.CreateSplineDocument();
        var connection = source.Connections.Single(item => item.Id == connectionId);
        var route = source.Corridors.Single(item => item.ConnectionId == connectionId).Route;
        OperationResult<DungeonDocument>? selfIntersecting = null;
        EditorCommand? selfIntersectingCommand = null;
        var offsets = new[] { -120_000, -60_000, -30_000, 30_000, 60_000, 120_000 };

        for (var spanIndex = 0; spanIndex < route.SplineSegments.Count && selfIntersecting == null; spanIndex++)
        for (var controlPointIndex = 1; controlPointIndex <= 2 && selfIntersecting == null; controlPointIndex++)
        foreach (var deltaX2 in offsets)
        foreach (var deltaY2 in offsets)
        {
            var command = new MoveSplineControlPointCommand(connectionId, spanIndex, controlPointIndex,
                deltaX2, deltaY2, breakTangent: true);
            var applied = EditorCommandPreview.ApplyForAuthoring(source, command);
            if (!applied.Success || applied.Value == null) continue;
            var candidateRoute = applied.Value.Corridors.Single(item => item.ConnectionId == connectionId).Route;
            if (SplineRouteGeometry.TryMaterialize(applied.Value, connection, candidateRoute.SplineSegments,
                    out _, out var materializeError)
                || !materializeError.Contains("cross or touch nonadjacent segments", StringComparison.Ordinal)) continue;
            selfIntersecting = applied;
            selfIntersectingCommand = command;
            break;
        }

        Assert.That(selfIntersecting, Is.Not.Null,
            "The fixture must produce a structurally valid, intentionally self-intersecting authored spline.");
        var candidate = selfIntersecting!.Value!;
        Assert.That(candidate.SchemaVersion, Is.EqualTo(5));
        Assert.That(candidate.DocumentState, Is.EqualTo(DungeonDocumentState.Draft));
        var scene = DungeonSceneBuilder.Build(candidate);
        var centerline = scene.SplineCenterlines.Single(item => item.ConnectionId == connectionId);
        Assert.That(centerline.Points, Is.Not.Empty);
        Assert.That(centerline.HasReliableFootprint, Is.False);
        Assert.That(centerline.VisualWidthCm, Is.EqualTo(DocumentLimits.MinimumPassageWidthCm));
        Assert.That(centerline.VisualColor, Is.EqualTo(candidate.Appearance.CorridorFill));
        Assert.That(scene.Fills.Any(fill => fill.IsCorridor && fill.ConnectionId == connectionId), Is.False,
            "A self-intersecting edit must not be rendered with its previous cached footprint.");
        var selectablePoint = centerline.Points[centerline.Points.Count / 2];
        Assert.That(SceneHitTest.PassageCandidatesAt(scene, selectablePoint.X2 / 2d, selectablePoint.Y2 / 2d),
            Does.Contain(connectionId), "The authored fallback stroke remains hit-testable without a physical polygon.");

        var session = new EditorSession(codec);
        Assert.That(session.ReplaceForAuthoring(session.Snapshot.Revision, source, asSaved: true).Success, Is.True);
        var edited = session.ApplyForAuthoring(session.Snapshot.Revision, selfIntersectingCommand!);
        Assert.That(edited.Success, Is.True, string.Join(Environment.NewLine, edited.Diagnostics));
        var draftBytes = codec.WriteAuthoringDocument(edited.Value!.Document!);
        Assert.That(codec.ReadForAuthoring(draftBytes).Success, Is.True,
            "The intentionally self-intersecting draft survives Save/Reopen validation.");
        Assert.That(session.ValidateAndPromoteDraft(session.Snapshot.Revision).Success, Is.False,
            "Simulation-ready promotion still rejects the physically invalid spline.");
    }

    private static double MaximumSourceToRefitDeviationCm(
        IReadOnlyList<CubicBezierSegment> source, CubicBezierSegment refit)
    {
        var refitPoints = Enumerable.Range(0, 2_001)
            .Select(index => Evaluate(refit, index / 2_000d)).ToArray();
        var maximum = 0d;
        foreach (var segment in source)
        for (var index = 0; index <= 1_000; index++)
        {
            var point = Evaluate(segment, index / 1_000d);
            var nearest = refitPoints.Min(candidate => Math.Sqrt(
                Math.Pow(point.X - candidate.X, 2) + Math.Pow(point.Y - candidate.Y, 2)));
            maximum = Math.Max(maximum, nearest);
        }
        return maximum;
    }

    private static (double X, double Y) Evaluate(CubicBezierSegment segment, double t)
    {
        var u = 1 - t;
        var x = u * u * u * segment.Start.X2 + 3 * u * u * t * segment.Control1.X2
            + 3 * u * t * t * segment.Control2.X2 + t * t * t * segment.End.X2;
        var y = u * u * u * segment.Start.Y2 + 3 * u * u * t * segment.Control1.Y2
            + 3 * u * t * t * segment.Control2.Y2 + t * t * t * segment.End.Y2;
        return (x / 2d, y / 2d);
    }
}
