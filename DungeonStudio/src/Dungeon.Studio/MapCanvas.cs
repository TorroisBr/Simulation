using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Dungeon.Core;
using Simulation.Ui.Viewport;

namespace Dungeon.Studio;

internal sealed class MapCanvas : Control
{
    private enum Gesture { None, Pan, CreateRoom, MoveRoom, MoveVertex, ResizeCorner, MoveDoor, MoveCorridorSegment, MoveSplineControl, MoveSplineAnchor, SelectSplineAnchor, SelectRoom, SelectPassage, ConnectRooms }

    private MapScene? _scene;
    private HashSet<string> _routeConnections = new(StringComparer.Ordinal);
    internal IReadOnlySet<string> RouteConnections => _routeConnections;
    internal void SetRouteConnections(IEnumerable<string> ids)
    {
        _routeConnections = ids.ToHashSet(StringComparer.Ordinal);
        InvalidateVisual();
    }
    private string? _selectedRoomId;
    private string? _selectedPassageId;
    private double _scale = 0.04;
    private double _centerX;
    private double _centerY;
    private double _panX;
    private double _panY;
    private Point _pressPoint;
    private Point _lastPoint;
    private PointCm _worldAnchor;
    private PointCm _worldCurrent;
    private PointCm _worldGeometryOffset;
    private PointHalfCm _worldSplineCurrent;
    private PointHalfCm _worldSplineGeometryOffset;
    private Gesture _gesture;
    private bool _pressed;
    private bool _gestureMoved;
    private IReadOnlyList<string> _gesturePassageCandidates = Array.Empty<string>();
    private IReadOnlyList<string> _lastPassageCycleCandidates = Array.Empty<string>();
    private Point _lastPassageCyclePoint;
    private int _lastPassageCycleIndex = -1;
    private bool _fitPending;
    private IPointer? _activePointer;
    private EditorMapTool _tool = EditorMapTool.Select;
    private string? _gestureRoomId;
    private int _gestureVertexIndex = -1;
    private int _gesturePathSegmentIndex = -1;
    private PointCm _gesturePathHandlePoint;
    private bool _gesturePathHandleIsVertical;
    private SplineControlHandle? _gestureSplineControlHandle;
    private SplineAnchorPoint? _gestureSplineAnchorPoint;
    private bool _breakSplineTangentForGesture;
    private int? _selectedSplineAnchorIndex;
    private string? _gestureDoorId;
    private string? _gestureDoorConnectionId;
    private GeometryDragPreview? _geometryPreview;
    private GeometryDragPreview? _commandPreview;

    private MapScene? SceneForRender => _geometryPreview is
        { Command: MoveSplineControlPointCommand or MoveSplineAnchorCommand } geometryPreview
            ? geometryPreview.Scene
            : _commandPreview is { Command: MoveSplineControlPointCommand or MoveSplineAnchorCommand } commandPreview
                ? commandPreview.Scene
                : _scene;

    public event Action<string?>? RoomSelected;
    public event Action<string>? PassageSelected;
    public event Action<PointCm, PointCm>? RoomCreateRequested;
    public event Action<string?>? RoomConnectRequested;
    internal event Func<EditorCommand, GeometryDragPreview?>? GeometryPreviewRequested;
    internal event Action<GeometryDragPreview>? GeometryEditCommitted;
    internal event Action<string, int>? SplineAnchorInsertRequested;
    internal event Action<string, int>? SplineAnchorDeleteRequested;
    internal event Action? SplineAnchorSelectionChanged;
    internal event Action? GeometryPreviewChanged;
    public bool GridVisible { get; set; } = true;
    internal double ZoomScale => _scale;
    internal Point ViewOffset => new(_panX, _panY);
    internal string? SelectedRoomId => _selectedRoomId;
    internal string? SelectedPassageId => _selectedPassageId;
    internal GeometryDragPreview? ActiveGeometryPreview => _geometryPreview;
    internal GeometryDragPreview? ActiveCommandPreview => _commandPreview;
    internal bool HasActiveGesture => _pressed;
    internal string ActiveGestureKind => _gesture.ToString();
    internal int? SelectedSplineAnchorIndex => _selectedSplineAnchorIndex;
    internal IReadOnlyList<SplineAnchorPoint> SelectedSplineAnchors => SelectedPassageSplineAnchors();
    internal MapScene? SceneForInspector => SceneForRender;
    internal SplineControlHandle? GetSelectedSplineControlHandle(int spanIndex, int controlPointIndex) =>
        FindSplineHandle(spanIndex, controlPointIndex);
    internal int? SelectedSplineAnchorOutgoingSpanIndex
    {
        get
        {
            var anchors = SelectedPassageSplineAnchors();
            return _selectedSplineAnchorIndex is int selectedIndex && selectedIndex >= 0
                && selectedIndex < anchors.Length - 1 ? selectedIndex : null;
        }
    }
    internal bool CanAddPointAfterSelectedSplineAnchor => SelectedSplineAnchorOutgoingSpanIndex.HasValue
        && SelectedPassageSplineAnchors().Length - 1 < DocumentLimits.MaxSplineSpans;
    internal bool CanRemoveSelectedSplineAnchor => _selectedSplineAnchorIndex is int selectedIndex
        && selectedIndex > 0 && selectedIndex < SelectedPassageSplineAnchors().Length - 1;
    internal Point WorldToCanvasPoint(PointCm point) => ToScreen(point);
    internal Point WorldToCanvasPoint(PointHalfCm point) => ToScreen(point);
    public EditorMapTool Tool
    {
        get => _tool;
        set
        {
            if (_tool == value) return;
            CancelCurrentGesture();
            _tool = value;
            InvalidateVisual();
        }
    }

    public MapCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        MinWidth = 320;
        MinHeight = 240;
        SizeChanged += (_, _) => { if (_scene != null && _fitPending) FitToBounds(); };
    }

    public void SetScene(MapScene? scene, string? selectedRoomId, string? selectedPassageId, bool fit)
    {
        var selectionChanged = _selectedPassageId != selectedPassageId;
        _scene = scene;
        _geometryPreview = null;
        _commandPreview = null;
        _selectedRoomId = selectedRoomId;
        _selectedPassageId = selectedPassageId;
        var selectedAnchors = SelectedPassageSplineAnchors();
        if (selectionChanged || selectedAnchors.Length < 2
            || _selectedSplineAnchorIndex is int selectedIndex && selectedIndex >= selectedAnchors.Length)
            SetSelectedSplineAnchorIndex(null);
        if (scene != null && (fit || _scale <= 0.005))
        {
            _fitPending = true;
            FitToBounds();
        }
        InvalidateVisual();
    }

    internal bool InsertPointAfterSelectedSplineAnchor()
    {
        if (!CanAddPointAfterSelectedSplineAnchor || _selectedPassageId == null
            || _selectedSplineAnchorIndex is not int selectedIndex) return false;
        var countBefore = SelectedPassageSplineAnchors().Length;
        SplineAnchorInsertRequested?.Invoke(_selectedPassageId, selectedIndex);
        var inserted = SelectedPassageSplineAnchors().Length == countBefore + 1;
        if (inserted) SetSelectedSplineAnchorIndex(selectedIndex + 1);
        return inserted;
    }

    internal bool RemoveSelectedSplineAnchor()
    {
        if (!CanRemoveSelectedSplineAnchor || _selectedPassageId == null
            || _selectedSplineAnchorIndex is not int selectedIndex) return false;
        var countBefore = SelectedPassageSplineAnchors().Length;
        SplineAnchorDeleteRequested?.Invoke(_selectedPassageId, selectedIndex);
        var removed = SelectedPassageSplineAnchors().Length == countBefore - 1;
        if (removed) SetSelectedSplineAnchorIndex(Math.Max(0, selectedIndex - 1));
        return removed;
    }

    internal void SelectSplineAnchor(int anchorIndex)
    {
        var anchors = SelectedPassageSplineAnchors();
        if (anchorIndex < 0 || anchorIndex >= anchors.Length) return;
        SetSelectedSplineAnchorIndex(anchorIndex);
    }

    public void SetCommandPreview(GeometryDragPreview? preview)
    {
        _commandPreview = preview;
        GeometryPreviewChanged?.Invoke();
        InvalidateVisual();
    }

    public void CancelCurrentGesture()
    {
        _activePointer?.Capture(null);
        _activePointer = null;
        _pressed = false;
        _gesture = Gesture.None;
        _gestureRoomId = null;
        _gestureVertexIndex = -1;
        _gesturePathSegmentIndex = -1;
        _gestureSplineControlHandle = null;
        _gestureSplineAnchorPoint = null;
        _breakSplineTangentForGesture = false;
        _gestureDoorId = null;
        _gestureDoorConnectionId = null;
        _gestureMoved = false;
        var hadPreview = _geometryPreview != null;
        _geometryPreview = null;
        if (hadPreview) GeometryPreviewChanged?.Invoke();
        InvalidateVisual();
    }

    internal string SelectedSplineAnchorDetails
    {
        get
        {
            var anchors = SelectedPassageSplineAnchors();
            if (_selectedSplineAnchorIndex is not int index || index < 0 || index >= anchors.Length)
                return "Select a portal endpoint or spline anchor on the map. Portal endpoints remain fixed.";

            var anchor = anchors[index];
            var endpoint = index == 0 || index == anchors.Length - 1;
            var details = new List<string>
            {
                $"Point {index + 1} of {anchors.Length} — {(endpoint ? "portal endpoint (fixed)" : "intermediate anchor")}",
                $"Position: X {FormatHalfCm(anchor.Position.X2)} cm, Y {FormatHalfCm(anchor.Position.Y2)} cm"
            };
            var incoming = index > 0 ? FindSplineHandle(index - 1, 2) : null;
            var outgoing = index + 1 < anchors.Length ? FindSplineHandle(index, 1) : null;
            if (incoming != null)
                details.Add($"Incoming tangent handle: X {FormatHalfCm(incoming.Position.X2)} cm, Y {FormatHalfCm(incoming.Position.Y2)} cm");
            if (outgoing != null)
                details.Add($"Outgoing tangent handle: X {FormatHalfCm(outgoing.Position.X2)} cm, Y {FormatHalfCm(outgoing.Position.Y2)} cm");
            return string.Join(Environment.NewLine, details);
        }
    }

    public void SetSelection(string? selectedRoomId)
    {
        SetSelectionOnly(selectedRoomId, _selectedPassageId, reveal: false);
    }

    internal void SetSelectionOnly(string? selectedRoomId, string? selectedPassageId, bool reveal = false)
    {
        var passageChanged = _selectedPassageId != selectedPassageId;
        _selectedRoomId = selectedRoomId;
        _selectedPassageId = selectedPassageId;
        var anchors = SelectedPassageSplineAnchors();
        if (passageChanged || anchors.Length < 2
            || _selectedSplineAnchorIndex is int selectedIndex && selectedIndex >= anchors.Length)
            SetSelectedSplineAnchorIndex(null);
        if (reveal) RevealSelectedEntity();
        InvalidateVisual();
    }

    private void RevealSelectedEntity()
    {
        if (_scene == null || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var selectionBounds = GetSelectedEntityBoundsOnScreen();
        if (selectionBounds is not Rect target) return;
        if (target.Left >= 0 && target.Top >= 0
            && target.Right <= Bounds.Width && target.Bottom <= Bounds.Height)
            return;

        const double margin = 16;
        var availableWidth = Math.Max(0, Bounds.Width - margin * 2);
        var availableHeight = Math.Max(0, Bounds.Height - margin * 2);
        var oversized = target.Width > availableWidth || target.Height > availableHeight;
        var deltaX = oversized
            ? Bounds.Width / 2 - (target.X + target.Width / 2)
            : target.Left < margin ? margin - target.Left
            : target.Right > Bounds.Width - margin ? Bounds.Width - margin - target.Right
            : 0;
        var deltaY = oversized
            ? Bounds.Height / 2 - (target.Y + target.Height / 2)
            : target.Top < margin ? margin - target.Top
            : target.Bottom > Bounds.Height - margin ? Bounds.Height - margin - target.Bottom
            : 0;
        if (deltaX == 0 && deltaY == 0) return;
        _panX += deltaX;
        _panY += deltaY;
    }

    private Rect? GetSelectedEntityBoundsOnScreen()
    {
        if (_selectedRoomId != null)
        {
            var room = _scene!.Fills.FirstOrDefault(fill => !fill.IsCorridor && fill.OwnerId == _selectedRoomId);
            return room == null ? null : BoundsOf(room.Points.Select(ToScreen), 0);
        }

        if (_selectedPassageId == null) return null;
        var unmaterializedSpline = _scene!.SplineCenterlines.FirstOrDefault(path =>
            path.ConnectionId == _selectedPassageId && !path.HasReliableFootprint);
        if (unmaterializedSpline != null)
        {
            var visualRadius = Math.Max(1, unmaterializedSpline.VisualWidthCm * _scale / 2d);
            return BoundsOf(unmaterializedSpline.Points.Select(ToScreen), visualRadius);
        }

        var corridor = _scene.Fills.FirstOrDefault(fill => fill.IsCorridor && fill.ConnectionId == _selectedPassageId);
        if (corridor != null) return BoundsOf(corridor.Points.Select(ToScreen), 0);
        var spline = _scene.SplineCenterlines.FirstOrDefault(path => path.ConnectionId == _selectedPassageId);
        return spline == null
            ? null
            : BoundsOf(spline.Points.Select(ToScreen), Math.Max(1, spline.VisualWidthCm * _scale / 2d));
    }

    private static Rect? BoundsOf(IEnumerable<Point> points, double padding)
    {
        var values = points.ToArray();
        if (values.Length == 0) return null;
        var minX = values.Min(point => point.X) - padding;
        var minY = values.Min(point => point.Y) - padding;
        var maxX = values.Max(point => point.X) + padding;
        var maxY = values.Max(point => point.Y) + padding;
        return new Rect(minX, minY, Math.Max(0, maxX - minX), Math.Max(0, maxY - minY));
    }

    public void FitToBounds()
    {
        var scene = _scene;
        if (scene == null || Bounds.Width <= 0 || Bounds.Height <= 0) { _fitPending = true; return; }
        _centerX = ((double)scene.MinX + scene.MaxX) / 2.0;
        _centerY = ((double)scene.MinY + scene.MaxY) / 2.0;
        var width = Math.Max(1, scene.MaxX - scene.MinX);
        var height = Math.Max(1, scene.MaxY - scene.MinY);
        _scale = Math.Clamp(Math.Min((Bounds.Width - 96) / width, (Bounds.Height - 96) / height), 0.002, 0.5);
        _panX = 0;
        _panY = 0;
        _fitPending = false;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var scene = SceneForRender;
        var view = new Rect(Bounds.Size);
        context.DrawRectangle(Brush.Parse(scene?.Background ?? "#eee8d5"), null, view);
        if (scene == null)
        {
            DrawCenteredText(context, "Dungeon Studio", 24, Brush.Parse("#493b2a"), Bounds.Width / 2, Bounds.Height / 2 - 30);
            DrawCenteredText(context, "Enter a seed, then choose Generate to create a physical map.", 14,
                Brush.Parse("#766952"), Bounds.Width / 2, Bounds.Height / 2 + 8);
            DrawCenteredText(context, "Rooms, walls, doors and corridors will appear here.", 12,
                Brush.Parse("#8c806d"), Bounds.Width / 2, Bounds.Height / 2 + 34);
            return;
        }

        DrawSceneBase(context, scene);
        var wallWidth = Math.Clamp(_scale * 45, 1.4, 3.2);
        foreach (var fill in scene.Fills.Where(item => item.IsCorridor && item.ConnectionId != null && _routeConnections.Contains(item.ConnectionId)))
            context.DrawGeometry(null, new Pen(Brush.Parse("#008c88"), Math.Max(3, wallWidth + 1.4)), PolygonGeometry(fill.Points));
        foreach (var path in scene.SplineCenterlines.Where(item => _routeConnections.Contains(item.ConnectionId)))
            DrawSplineCenterline(context, path, "#008c88", Math.Max(2, wallWidth + 0.8));
        if (_selectedPassageId != null)
        {
            foreach (var fill in scene.Fills.Where(item => item.IsCorridor && item.ConnectionId == _selectedPassageId))
                context.DrawGeometry(null, new Pen(Brush.Parse("#b4773f"), Math.Max(3, wallWidth + 1.4)), PolygonGeometry(fill.Points));
            foreach (var path in scene.SplineCenterlines.Where(item => item.ConnectionId == _selectedPassageId))
                DrawSplineCenterline(context, path, "#b4773f", Math.Max(2, wallWidth + 0.8));
            foreach (var door in scene.Doors.Where(item => item.ConnectionId == _selectedPassageId))
                context.DrawLine(new Pen(Brush.Parse("#b4773f"), Math.Max(2.4, wallWidth)), ToScreen(door.A), ToScreen(door.B));
        }

        if (Tool == EditorMapTool.EditVertices && _selectedPassageId != null)
        {
            foreach (var door in scene.Doors.Where(item => item.ConnectionId == _selectedPassageId && item.CanMoveHandle))
            {
                var a = ToScreen(door.A);
                var b = ToScreen(door.B);
                var midpoint = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                context.DrawEllipse(Brush.Parse("#fffaf0"), new Pen(Brush.Parse("#94602f"), 2.2), midpoint, 6.5, 6.5);
            }
        }

        if (Tool == EditorMapTool.EditSpline && _selectedPassageId != null)
        {
            var anchors = SelectedPassageSplineAnchors();
            var centerline = scene.SplineCenterlines.FirstOrDefault(item => item.ConnectionId == _selectedPassageId);
            if (centerline != null)
            {
                DrawSplineCenterline(context, centerline);
                if (!centerline.HasReliableFootprint)
                    DrawText(context, centerline.IsApproximate
                        ? "Approximate spline centerline — current footprint unavailable"
                        : "Spline centerline only — current footprint unavailable",
                        11, Brush.Parse("#136b91"), new Point(14, Bounds.Height - 42));
            }
            foreach (var handle in scene.CorridorPathHandles.Where(item => item.ConnectionId == _selectedPassageId))
                context.DrawEllipse(Brush.Parse("#e9f3ff"), new Pen(Brush.Parse("#276b9a"), 2.2), ToScreen(handle.Position), 6.5, 6.5);
            foreach (var anchor in anchors)
            {
                var isEndpoint = anchor.AnchorIndex == 0 || anchor.AnchorIndex == anchors.Length - 1;
                var selected = anchor.AnchorIndex == _selectedSplineAnchorIndex;
                var point = ToScreen(anchor.Position);
                if (isEndpoint)
                {
                    var size = selected ? 14 : 11;
                    context.DrawRectangle(Brush.Parse("#fffaf0"),
                        new Pen(Brush.Parse(selected ? "#1588bd" : "#94602f"), selected ? 3 : 2),
                        new Rect(point.X - size / 2, point.Y - size / 2, size, size));
                }
                else
                {
                    context.DrawEllipse(Brush.Parse(selected ? "#d8ecff" : "#f5e7c9"),
                        new Pen(Brush.Parse(selected ? "#1588bd" : "#79512b"), selected ? 3 : 1.8), point,
                        selected ? 10 : 7.5, selected ? 10 : 7.5);
                }
            }
            foreach (var handle in scene.SplineControlHandles.Where(item => item.ConnectionId == _selectedPassageId))
            {
                var belongsToSelectedAnchor = _selectedSplineAnchorIndex is int selectedIndex
                    && (handle.SpanIndex == selectedIndex - 1 && handle.ControlPointIndex == 2
                        || handle.SpanIndex == selectedIndex && handle.ControlPointIndex == 1);
                context.DrawLine(new Pen(Brush.Parse(belongsToSelectedAnchor ? "#1588bd" : "#8a9aa4"),
                        belongsToSelectedAnchor ? 2 : 1.2),
                    ToScreen(handle.TangentAnchor), ToScreen(handle.Position));
                var point = ToScreen(handle.Position);
                var size = belongsToSelectedAnchor ? 10 : 8;
                context.DrawRectangle(Brush.Parse(belongsToSelectedAnchor ? "#d8f1ff" : "#e9f3ff"),
                    new Pen(Brush.Parse(belongsToSelectedAnchor ? "#1588bd" : "#276b9a"), belongsToSelectedAnchor ? 2.6 : 2),
                    new Rect(point.X - size / 2, point.Y - size / 2, size, size));
            }
        }

        if (_selectedRoomId != null)
        {
            var selected = scene.Fills.FirstOrDefault(fill => !fill.IsCorridor && fill.OwnerId == _selectedRoomId);
            if (selected != null)
            {
                context.DrawGeometry(null, new Pen(Brush.Parse("#b4773f"), Math.Max(2.2, wallWidth + 0.8)), PolygonGeometry(selected.Points));
                if (Tool is EditorMapTool.EditVertices or EditorMapTool.ResizeRoom)
                    foreach (var point in selected.Points)
                        context.DrawEllipse(Brush.Parse("#fffaf0"), new Pen(Brush.Parse("#75451f"), 1.8), ToScreen(point), 5.5, 5.5);
            }
        }

        DrawGesturePreview(context);
        if (_commandPreview != null && _commandPreview.Command is not MoveSplineControlPointCommand
            and not MoveSplineAnchorCommand)
            DrawValidatedGeometryPreview(context, _commandPreview);
        DrawSceneLabels(context, scene);
        var toolHint = ToolHint(Tool);
        DrawText(context, toolHint, 11, Brush.Parse("#756a59"), new Point(14, Bounds.Height - 24));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var properties = e.GetCurrentPoint(this).Properties;
        if (_scene == null) return;
        if (properties.IsMiddleButtonPressed)
        {
            _lastPassageCycleIndex = -1;
            Focus();
            _pressPoint = _lastPoint = e.GetPosition(this);
            _pressed = true;
            _gestureMoved = false;
            _gesture = Gesture.Pan;
            _activePointer = e.Pointer;
            e.Pointer.Capture(this);
            e.Handled = true;
            return;
        }
        if (!properties.IsLeftButtonPressed) return;
        Focus();
        _breakSplineTangentForGesture = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        _pressPoint = _lastPoint = e.GetPosition(this);
        _worldAnchor = _worldCurrent = Snap(ToWorld(_pressPoint));
        _worldSplineCurrent = ToHalfWorld(ToWorld(_pressPoint));
        _worldGeometryOffset = new PointCm(0, 0);
        _worldSplineGeometryOffset = new PointHalfCm(0, 0);
        _gestureRoomId = SceneHitTest.RoomAt(_scene, _worldAnchor.X, _worldAnchor.Y);
        var hitWorld = ToWorld(_pressPoint);
        _gesturePassageCandidates = SceneHitTest.PassageCandidatesAt(_scene, hitWorld.X, hitWorld.Y, 9 / _scale);
        if (_gesturePassageCandidates.Count == 0) _lastPassageCycleIndex = -1;
        _gestureVertexIndex = -1;
        _gesturePathSegmentIndex = -1;
        _gestureMoved = false;
        _pressed = true;
        _activePointer = e.Pointer;

        switch (Tool)
        {
            case EditorMapTool.CreateRoom:
                _gesture = _gestureRoomId != null ? Gesture.SelectRoom
                    : _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.CreateRoom;
                break;
            case EditorMapTool.MoveRoom:
                _gesture = _gestureRoomId != null ? Gesture.MoveRoom
                    : _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.None;
                if (_gestureRoomId != null) _selectedRoomId = _gestureRoomId;
                break;
            case EditorMapTool.EditVertices:
                var doorHandle = NearestDoorHandle(_selectedPassageId, _pressPoint);
                var selectedPassageIsNearest = _gesturePassageCandidates.Count == 0
                    || _gesturePassageCandidates[0] == doorHandle?.ConnectionId;
                if (doorHandle != null && selectedPassageIsNearest)
                {
                    _gestureDoorId = doorHandle.Id;
                    _gestureDoorConnectionId = doorHandle.ConnectionId;
                    _gestureRoomId = null;
                    _worldGeometryOffset = new PointCm(
                        (doorHandle.A.X + doorHandle.B.X) / 2 - _worldAnchor.X,
                        (doorHandle.A.Y + doorHandle.B.Y) / 2 - _worldAnchor.Y);
                    _gesture = Gesture.MoveDoor;
                }
                else
                {
                    _gestureVertexIndex = _selectedRoomId == null
                        ? -1
                        : NearestVertex(_selectedRoomId, _pressPoint);
                    if (_gestureVertexIndex >= 0)
                        _gestureRoomId = _selectedRoomId;
                    _gesture = _gestureVertexIndex >= 0
                        ? Gesture.MoveVertex
                        : _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.SelectRoom;
                    if (_gestureVertexIndex >= 0)
                        _worldGeometryOffset = PointOffsetAtVertex(_gestureRoomId!, _gestureVertexIndex, _worldAnchor);
                    if (_gestureRoomId != null) _selectedRoomId = _gestureRoomId;
                }
                break;
            case EditorMapTool.ResizeRoom:
                _gestureVertexIndex = _selectedRoomId == null
                    ? -1
                    : NearestVertex(_selectedRoomId, _pressPoint);
                if (_gestureVertexIndex >= 0)
                    _gestureRoomId = _selectedRoomId;
                _gesture = _gestureVertexIndex >= 0
                    ? Gesture.ResizeCorner
                    : _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.SelectRoom;
                if (_gestureVertexIndex >= 0)
                    _worldGeometryOffset = PointOffsetAtVertex(_gestureRoomId!, _gestureVertexIndex, _worldAnchor);
                if (_gestureRoomId != null) _selectedRoomId = _gestureRoomId;
                break;
            case EditorMapTool.EditSpline:
            {
                var splineAnchor = NearestSplineAnchor(_selectedPassageId, _pressPoint);
                var splineHandle = NearestSplineControl(_selectedPassageId, _pressPoint);
                var anchorHitIsCloser = splineAnchor != null && (splineHandle == null
                    || ScreenDistanceSquared(splineAnchor.Position, _pressPoint)
                        <= ScreenDistanceSquared(splineHandle.Position, _pressPoint));
                if (anchorHitIsCloser)
                {
                    _gestureSplineAnchorPoint = splineAnchor;
                    SetSelectedSplineAnchorIndex(splineAnchor!.AnchorIndex);
                    var anchors = SelectedPassageSplineAnchors();
                    if (splineAnchor.AnchorIndex == 0 || splineAnchor.AnchorIndex >= anchors.Length - 1)
                    {
                        _gesture = Gesture.SelectSplineAnchor;
                        break;
                    }
                    _worldSplineGeometryOffset = new PointHalfCm(
                        splineAnchor.Position.X2 - _worldSplineCurrent.X2,
                        splineAnchor.Position.Y2 - _worldSplineCurrent.Y2);
                    _gesture = Gesture.MoveSplineAnchor;
                    break;
                }
                if (splineHandle != null)
                {
                    SetSelectedSplineAnchorIndex(splineHandle.ControlPointIndex == 1
                        ? splineHandle.SpanIndex : splineHandle.SpanIndex + 1);
                    _gestureSplineControlHandle = splineHandle;
                    _worldSplineGeometryOffset = new PointHalfCm(
                        splineHandle.Position.X2 - _worldSplineCurrent.X2,
                        splineHandle.Position.Y2 - _worldSplineCurrent.Y2);
                    _gesture = Gesture.MoveSplineControl;
                    break;
                }
                _gesture = _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.SelectRoom;
                break;
            }
            case EditorMapTool.EditCorridor:
            {
                var pathHandle = NearestPathHandle(_selectedPassageId, _pressPoint);
                if (pathHandle == null || _gesturePassageCandidates.Count > 0
                    && _gesturePassageCandidates[0] != pathHandle.ConnectionId)
                {
                    _gesture = _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.SelectRoom;
                    break;
                }
                _gesturePathSegmentIndex = pathHandle.SegmentIndex;
                _gesturePathHandlePoint = pathHandle.Position;
                _gesturePathHandleIsVertical = pathHandle.IsVertical;
                _worldGeometryOffset = new PointCm(pathHandle.Position.X - _worldAnchor.X, pathHandle.Position.Y - _worldAnchor.Y);
                _gesture = Gesture.MoveCorridorSegment;
                break;
            }
            case EditorMapTool.ConnectRooms:
                _gesture = _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.ConnectRooms;
                break;
            default:
                _gesture = _gesturePassageCandidates.Count > 0 ? Gesture.SelectPassage : Gesture.SelectRoom;
                break;
        }

        e.Pointer.Capture(this);
        e.Handled = true;
        InvalidateVisual();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_pressed) return;
        if (_gesture == Gesture.MoveSplineControl)
            _breakSplineTangentForGesture = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var current = e.GetPosition(this);
        var distance = Math.Abs(current.X - _pressPoint.X) + Math.Abs(current.Y - _pressPoint.Y);
        if (distance > (_gesture == Gesture.MoveDoor ? 1 : 4))
        {
            _gestureMoved = true;
        }
        var previousWorld = _worldCurrent;
        _worldCurrent = Snap(ToWorld(current));
        var previousSplineWorld = _worldSplineCurrent;
        _worldSplineCurrent = ToHalfWorld(ToWorld(current));

        if (_gesture == Gesture.Pan)
        {
            _panX += current.X - _lastPoint.X;
            _panY += current.Y - _lastPoint.Y;
        }
        else if (_gestureMoved && (_gesture is Gesture.MoveSplineControl or Gesture.MoveSplineAnchor
                     ? _worldSplineCurrent != previousSplineWorld
                     : _worldCurrent != previousWorld))
        {
            UpdateGeometryPreview();
        }
        _lastPoint = current;
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_pressed) return;
        if (_gesture == Gesture.MoveSplineControl)
            _breakSplineTangentForGesture = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        var current = e.GetPosition(this);
        var scene = _scene;
        var world = Snap(ToWorld(current));
        _worldCurrent = world;
        if (_gesture is Gesture.MoveSplineControl or Gesture.MoveSplineAnchor)
            _worldSplineCurrent = ToHalfWorld(ToWorld(current));
        if (_gestureMoved) UpdateGeometryPreview();
        var roomAtRelease = scene == null ? null : SceneHitTest.RoomAt(scene, world.X, world.Y);

        switch (_gesture)
        {
            case Gesture.CreateRoom when _gestureMoved:
                RoomCreateRequested?.Invoke(_worldAnchor, world);
                break;
            case Gesture.MoveRoom when _gestureRoomId != null:
            {
                var preview = _geometryPreview;
                RoomSelected?.Invoke(_gestureRoomId);
                if (_gestureMoved && preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.ResizeCorner when _gestureRoomId != null && _gestureVertexIndex >= 0:
            {
                var preview = _geometryPreview;
                RoomSelected?.Invoke(_gestureRoomId);
                if (_gestureMoved && preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.MoveDoor when _gestureDoorConnectionId != null && _gestureDoorId != null:
            {
                var preview = _geometryPreview;
                if (_gestureMoved)
                    if (preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.MoveCorridorSegment when _selectedPassageId != null && _gesturePathSegmentIndex >= 0:
            {
                var preview = _geometryPreview;
                if (_gestureMoved && preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.MoveSplineControl when _gestureSplineControlHandle != null:
            {
                var preview = _geometryPreview;
                if (_gestureMoved && preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.MoveSplineAnchor when _gestureSplineAnchorPoint != null:
            {
                var preview = _geometryPreview;
                if (_gestureMoved && preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.MoveVertex when _gestureRoomId != null && _gestureVertexIndex >= 0:
            {
                var preview = _geometryPreview;
                RoomSelected?.Invoke(_gestureRoomId);
                if (_gestureMoved && preview != null) GeometryEditCommitted?.Invoke(preview);
                break;
            }
            case Gesture.ConnectRooms:
                RoomSelected?.Invoke(roomAtRelease);
                if (roomAtRelease != null) RoomConnectRequested?.Invoke(roomAtRelease);
                break;
            case Gesture.SelectRoom:
                if (!_gestureMoved) RoomSelected?.Invoke(roomAtRelease);
                break;
            case Gesture.SelectPassage:
                if (!_gestureMoved && _gesturePassageCandidates.Count > 0)
                    PassageSelected?.Invoke(ChoosePassageCandidate(_gesturePassageCandidates, current));
                break;
        }

        _pressed = false;
        _gesture = Gesture.None;
        _breakSplineTangentForGesture = false;
        _gestureRoomId = null;
        _gestureVertexIndex = -1;
        _gesturePathSegmentIndex = -1;
        _gestureSplineControlHandle = null;
        _gestureSplineAnchorPoint = null;
        _gesturePassageCandidates = Array.Empty<string>();
        _gestureDoorId = null;
        _gestureDoorConnectionId = null;
        e.Pointer.Capture(null);
        _activePointer = null;
        var hadPreview = _geometryPreview != null;
        _geometryPreview = null;
        if (hadPreview) GeometryPreviewChanged?.Invoke();
        e.Handled = true;
        InvalidateVisual();
    }

    private string ChoosePassageCandidate(IReadOnlyList<string> candidates, Point clickPoint)
    {
        if (candidates.Count == 1)
        {
            _lastPassageCycleCandidates = candidates.ToArray();
            _lastPassageCyclePoint = clickPoint;
            _lastPassageCycleIndex = 0;
            return candidates[0];
        }

        var dx = clickPoint.X - _lastPassageCyclePoint.X;
        var dy = clickPoint.Y - _lastPassageCyclePoint.Y;
        if (_lastPassageCycleIndex >= 0 && dx * dx + dy * dy <= 144
            && _lastPassageCycleCandidates.SequenceEqual(candidates, StringComparer.Ordinal))
            _lastPassageCycleIndex = (_lastPassageCycleIndex + 1) % candidates.Count;
        else
        {
            _lastPassageCycleCandidates = candidates.ToArray();
            _lastPassageCycleIndex = 0;
        }
        _lastPassageCyclePoint = clickPoint;
        return candidates[_lastPassageCycleIndex];
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        var scene = _scene;
        if (scene == null) return;
        var mouse = e.GetPosition(this);
        ZoomAt(mouse, e.Delta.Y > 0 ? 1.12 : 1 / 1.12);
        e.Handled = true;
    }

    internal void ZoomAt(Point mouse, double factor)
    {
        _lastPassageCycleIndex = -1;
        var currentTransform = SnapshotViewportTransform();
        var newScale = Math.Clamp(_scale * factor, 0.002, 0.8);
        if (!currentTransform.TryReanchor(newScale,
                new ViewportPoint(mouse.X, mouse.Y), out var reanchored)) return;
        _scale = reanchored.Scale;
        _panX = reanchored.Pan.X;
        _panY = reanchored.Pan.Y;
        InvalidateVisual();
    }

    private PointCm PointOffsetAtVertex(string roomId, int vertexIndex, PointCm pointerAnchor)
    {
        var fill = _scene?.Fills.FirstOrDefault(item => !item.IsCorridor && item.OwnerId == roomId);
        if (fill == null || vertexIndex < 0 || vertexIndex >= fill.Points.Count) return new PointCm(0, 0);
        var vertex = fill.Points[vertexIndex];
        return new PointCm(vertex.X - pointerAnchor.X, vertex.Y - pointerAnchor.Y);
    }

    private void UpdateGeometryPreview()
    {
        var command = CurrentGeometryCommand();
        _geometryPreview = command == null ? null : GeometryPreviewRequested?.Invoke(command);
        GeometryPreviewChanged?.Invoke();
        InvalidateVisual();
    }

    private EditorCommand? CurrentGeometryCommand()
    {
        if (_scene == null) return null;
        var target = new PointCm(_worldCurrent.X + _worldGeometryOffset.X, _worldCurrent.Y + _worldGeometryOffset.Y);
        switch (_gesture)
        {
            case Gesture.MoveRoom when _gestureRoomId != null:
                return new MoveRoomCommand(_gestureRoomId,
                    target.X - _worldAnchor.X, target.Y - _worldAnchor.Y);
            case Gesture.MoveVertex when _gestureRoomId != null && _gestureVertexIndex >= 0:
            {
                var fill = _scene.Fills.FirstOrDefault(item => !item.IsCorridor && item.OwnerId == _gestureRoomId);
                if (fill == null || _gestureVertexIndex >= fill.Points.Count) return null;
                var vertices = fill.Points.ToArray();
                vertices[_gestureVertexIndex] = target;
                return new EditRoomVerticesCommand(_gestureRoomId, new PolygonCm(vertices));
            }
            case Gesture.ResizeCorner when _gestureRoomId != null && _gestureVertexIndex >= 0:
            {
                var fill = _scene.Fills.FirstOrDefault(item => !item.IsCorridor && item.OwnerId == _gestureRoomId);
                if (fill == null || fill.Points.Count != 4 || _gestureVertexIndex >= fill.Points.Count) return null;
                var minX = fill.Points.Min(point => point.X); var maxX = fill.Points.Max(point => point.X);
                var minY = fill.Points.Min(point => point.Y); var maxY = fill.Points.Max(point => point.Y);
                switch (_gestureVertexIndex)
                {
                    case 0: minX = target.X; minY = target.Y; break;
                    case 1: maxX = target.X; minY = target.Y; break;
                    case 2: maxX = target.X; maxY = target.Y; break;
                    case 3: minX = target.X; maxY = target.Y; break;
                }
                return new ResizeRoomCommand(_gestureRoomId, new PolygonCm(new[]
                {
                    new PointCm(minX, minY), new PointCm(maxX, minY),
                    new PointCm(maxX, maxY), new PointCm(minX, maxY)
                }));
            }
            case Gesture.MoveDoor when _gestureDoorConnectionId != null && _gestureDoorId != null:
                return new RelocatePortalCommand(_gestureDoorConnectionId, _gestureDoorId, target);
            case Gesture.MoveSplineControl when _gestureSplineControlHandle != null:
            {
                var handle = _gestureSplineControlHandle;
                var pointTarget = new PointHalfCm(
                    checked(_worldSplineCurrent.X2 + _worldSplineGeometryOffset.X2),
                    checked(_worldSplineCurrent.Y2 + _worldSplineGeometryOffset.Y2));
                return new MoveSplineControlPointCommand(handle.ConnectionId, handle.SpanIndex,
                    handle.ControlPointIndex, pointTarget.X2 - handle.Position.X2,
                    pointTarget.Y2 - handle.Position.Y2, _breakSplineTangentForGesture);
            }
            case Gesture.MoveSplineAnchor when _gestureSplineAnchorPoint != null:
            {
                var anchor = _gestureSplineAnchorPoint;
                var pointTarget = new PointHalfCm(
                    checked(_worldSplineCurrent.X2 + _worldSplineGeometryOffset.X2),
                    checked(_worldSplineCurrent.Y2 + _worldSplineGeometryOffset.Y2));
                return new MoveSplineAnchorCommand(anchor.ConnectionId, anchor.AnchorIndex,
                    pointTarget.X2 - anchor.Position.X2, pointTarget.Y2 - anchor.Position.Y2);
            }
            case Gesture.MoveCorridorSegment when _selectedPassageId != null && _gesturePathSegmentIndex >= 0:
            {
                var segmentTarget = new PointCm(_worldCurrent.X + _worldGeometryOffset.X, _worldCurrent.Y + _worldGeometryOffset.Y);
                var deltaX = _gesturePathHandleIsVertical ? segmentTarget.X - _gesturePathHandlePoint.X : 0;
                var deltaY = _gesturePathHandleIsVertical ? 0 : segmentTarget.Y - _gesturePathHandlePoint.Y;
                return new MoveCorridorSegmentCommand(_selectedPassageId, _gesturePathSegmentIndex, deltaX, deltaY);
            }
            default:
                return null;
        }
    }

    private void DrawValidatedGeometryPreview(DrawingContext context, GeometryDragPreview preview)
    {
        var accent = preview.IsConstrained || preview.IsBlocked ? "#B2602B" : "#94602F";
        foreach (var fill in preview.Scene.Fills)
        {
            var original = _scene?.Fills.FirstOrDefault(item => item.OwnerId == fill.OwnerId);
            if (original != null && original.Points.SequenceEqual(fill.Points)) continue;
            context.DrawGeometry(new SolidColorBrush(Color.Parse(accent), 0.28),
                new Pen(Brush.Parse(accent), 2.6), PolygonGeometry(fill.Points));
        }
        foreach (var door in preview.Scene.Doors)
        {
            var original = _scene?.Doors.FirstOrDefault(item => item.Id == door.Id);
            if (original != null && original.A == door.A && original.B == door.B) continue;
            context.DrawLine(new Pen(Brush.Parse(accent), 4), ToScreen(door.A), ToScreen(door.B));
        }
        foreach (var anchor in preview.Scene.SplineAnchorPoints)
        {
            var original = _scene?.SplineAnchorPoints.FirstOrDefault(item => item.ConnectionId == anchor.ConnectionId
                && item.AnchorIndex == anchor.AnchorIndex);
            if (original != null && original.Position == anchor.Position) continue;
            context.DrawEllipse(Brush.Parse("#fffaf0"), new Pen(Brush.Parse(accent), 2.4),
                ToScreen(anchor.Position), 7.5, 7.5);
        }
        foreach (var handle in preview.Scene.SplineControlHandles)
        {
            var original = _scene?.SplineControlHandles.FirstOrDefault(item => item.ConnectionId == handle.ConnectionId
                && item.SpanIndex == handle.SpanIndex && item.ControlPointIndex == handle.ControlPointIndex);
            if (original != null && original.Position == handle.Position) continue;
            context.DrawLine(new Pen(Brush.Parse(accent), 1.8),
                ToScreen(handle.TangentAnchor), ToScreen(handle.Position));
            var point = ToScreen(handle.Position);
            const double size = 8;
            context.DrawRectangle(Brush.Parse("#fffaf0"), new Pen(Brush.Parse(accent), 2.4),
                new Rect(point.X - size / 2, point.Y - size / 2, size, size));
        }
        DrawText(context, preview.Message, 11, Brush.Parse(accent), new Point(14, Bounds.Height - 42));
    }

    internal Avalonia.Media.Imaging.RenderTargetBitmap RenderMapPng(string floorLabel, string state, double dpiScale)
    {
        var scene = _scene ?? throw new InvalidOperationException("No map is open.");
        var width = Bounds.Width;
        var height = Bounds.Height;
        var totalHeight = height + 36;
        if (!double.IsFinite(dpiScale) || dpiScale <= 0 || !double.IsFinite(width) || !double.IsFinite(height)
            || width <= 0 || height <= 0 || !double.IsFinite(_scale) || _scale <= 0)
            throw new InvalidOperationException("The map viewport has no valid dimensions.");
        var pw = Math.Ceiling(width * dpiScale);
        var ph = Math.Ceiling(totalHeight * dpiScale);
        if (pw > 8192 || ph > 8192 || pw * ph > 32_000_000 || pw < 1 || ph < 1)
            throw new InvalidOperationException("The map exceeds the PNG pixel budget.");
        var bitmap = new Avalonia.Media.Imaging.RenderTargetBitmap(
            new PixelSize((int)pw, (int)ph), new Vector(96 * dpiScale, 96 * dpiScale));
        try
        {
            using var context = bitmap.CreateDrawingContext();
            using (context.PushClip(new Rect(0, 0, width, height)))
            {
                context.DrawRectangle(Brush.Parse(scene.Background ?? "#eee8d5"), null, new Rect(0, 0, width, height));
                DrawSceneBase(context, scene);
                DrawSceneLabels(context, scene);
            }
            context.DrawRectangle(Brush.Parse("#fffaf0"), null, new Rect(0, height, width, 36));
            var scale = (1 / (_scale * dpiScale)).ToString("0.###", CultureInfo.InvariantCulture);
            DrawText(context, floorLabel + " · " + state + " · " + scale + " cm/px", 12,
                Brush.Parse("#493b2a"), new Point(10, height + 9));
            return bitmap;
        }
        catch { bitmap.Dispose(); throw; }
    }
    private void DrawSceneBase(DrawingContext context, MapScene scene)
    {
        foreach (var fill in scene.Fills)
            context.DrawGeometry(Brush.Parse(fill.Color), null, PolygonGeometry(fill.Points));
        if (GridVisible) DrawGrid(context, scene);

        // Authored spline paths are presentation geometry, not physical footprints. Draw them
        // after room fills so a route remains visible when it crosses a room or has no polygon.
        foreach (var path in scene.SplineCenterlines)
            DrawSplineVisualCorridor(context, path);

        var wallWidth = Math.Clamp(_scale * 45, 1.4, 3.2);
        foreach (var wall in scene.Walls)
            context.DrawLine(new Pen(Brush.Parse(wall.Color), wallWidth), ToScreen(wall.A), ToScreen(wall.B));

        foreach (var door in scene.Doors)
        {
            var a = ToScreen(door.A);
            var b = ToScreen(door.B);
            var midpoint = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2);
            var leafEnd = new Point(a.X + (midpoint.X - a.X) * 0.72, a.Y + (midpoint.Y - a.Y) * 0.72);
            context.DrawLine(new Pen(Brush.Parse(door.Color), Math.Max(1.2, wallWidth * 0.75)), a, leafEnd);
        }

    }
    private void DrawSceneLabels(DrawingContext context, MapScene scene)
    {
        foreach (var label in scene.Labels)
        {
            var point = ToScreen(label.Center);
            var size = Math.Clamp(_scale * 230, 10, 18);
            if (label.MaximumWidthCm > 0)
            {
                var availableWidth = Math.Max(1, label.MaximumWidthCm * _scale * 0.84);
                var measured = new FormattedText(label.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface(FontFamily.Default), size, Brush.Parse(label.Color));
                if (measured.Width > availableWidth)
                    size = Math.Max(6, size * availableWidth / measured.Width);
            }
            DrawCenteredText(context, label.Text, size, Brush.Parse(label.Color), point.X, point.Y);
        }
    }
    private void DrawGesturePreview(DrawingContext context)
    {
        if (_gesture is Gesture.MoveSplineControl or Gesture.MoveSplineAnchor)
        {
            if (_geometryPreview?.IsBlocked == true) DrawValidatedGeometryPreview(context, _geometryPreview);
            return;
        }
        if (_gesture is Gesture.MoveRoom or Gesture.MoveVertex or Gesture.ResizeCorner or Gesture.MoveDoor
            or Gesture.MoveCorridorSegment)
        {
            if (_geometryPreview != null) DrawValidatedGeometryPreview(context, _geometryPreview);
            return;
        }
        if (_gesture == Gesture.CreateRoom && _pressed && _gestureMoved)
        {
            var minX = Math.Min(_worldAnchor.X, _worldCurrent.X);
            var minY = Math.Min(_worldAnchor.Y, _worldCurrent.Y);
            var width = Math.Abs(_worldCurrent.X - _worldAnchor.X);
            var height = Math.Abs(_worldCurrent.Y - _worldAnchor.Y);
            var preview = new[]
            {
                new PointCm(minX, minY), new PointCm(minX + width, minY),
                new PointCm(minX + width, minY + height), new PointCm(minX, minY + height)
            };
            context.DrawGeometry(new SolidColorBrush(Color.Parse("#94602f"), 0.22),
                new Pen(Brush.Parse("#75451f"), 2), PolygonGeometry(preview));
        }
    }

    private DoorGlyph? NearestDoorHandle(string? connectionId, Point screenPoint)
    {
        if (_scene == null || connectionId == null) return null;
        DoorGlyph? best = null;
        var bestDistance = 20d * 20d;
        foreach (var door in _scene.Doors.Where(item => item.ConnectionId == connectionId && item.CanMoveHandle))
        {
            var a = ToScreen(door.A);
            var b = ToScreen(door.B);
            var midpoint = new Point((a.X + b.X) / 2, (a.Y + b.Y) / 2);
            var dx = midpoint.X - screenPoint.X;
            var dy = midpoint.Y - screenPoint.Y;
            var distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            best = door;
            bestDistance = distance;
        }
        return best;
    }

    private CorridorPathHandle? NearestPathHandle(string? connectionId, Point screenPoint)
    {
        if (_scene == null || connectionId == null) return null;
        CorridorPathHandle? best = null;
        var bestDistance = 20d * 20d;
        foreach (var handle in _scene.CorridorPathHandles.Where(item => item.ConnectionId == connectionId))
        {
            var point = ToScreen(handle.Position);
            var dx = point.X - screenPoint.X;
            var dy = point.Y - screenPoint.Y;
            var distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            best = handle;
            bestDistance = distance;
        }
        return best;
    }

    private SplineControlHandle? NearestSplineControl(string? connectionId, Point screenPoint)
    {
        if (_scene == null || connectionId == null) return null;
        SplineControlHandle? best = null;
        var bestDistance = 20d * 20d;
        foreach (var handle in _scene.SplineControlHandles.Where(item => item.ConnectionId == connectionId))
        {
            var point = ToScreen(handle.Position);
            var dx = point.X - screenPoint.X;
            var dy = point.Y - screenPoint.Y;
            var distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            best = handle;
            bestDistance = distance;
        }
        return best;
    }

    private SplineAnchorPoint? NearestSplineAnchor(string? connectionId, Point screenPoint)
    {
        if (_scene == null || connectionId == null) return null;
        var anchors = _scene.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId)
            .OrderBy(item => item.AnchorIndex).ToArray();
        if (anchors.Length < 2) return null;
        SplineAnchorPoint? best = null;
        var bestDistance = 18d * 18d;
        foreach (var anchor in anchors)
        {
            var point = ToScreen(anchor.Position);
            var dx = point.X - screenPoint.X;
            var dy = point.Y - screenPoint.Y;
            var distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            best = anchor;
            bestDistance = distance;
        }
        return best;
    }

    private SplineAnchorPoint[] SelectedPassageSplineAnchors() => SceneForRender == null || _selectedPassageId == null
        ? Array.Empty<SplineAnchorPoint>()
        : SceneForRender.SplineAnchorPoints.Where(item => item.ConnectionId == _selectedPassageId)
            .OrderBy(item => item.AnchorIndex).ToArray();

    private SplineControlHandle? FindSplineHandle(int spanIndex, int controlPointIndex) => SceneForRender == null
        || _selectedPassageId == null
        ? null
        : SceneForRender.SplineControlHandles.FirstOrDefault(item => item.ConnectionId == _selectedPassageId
            && item.SpanIndex == spanIndex && item.ControlPointIndex == controlPointIndex);

    private void SetSelectedSplineAnchorIndex(int? anchorIndex)
    {
        if (_selectedSplineAnchorIndex == anchorIndex) return;
        _selectedSplineAnchorIndex = anchorIndex;
        SplineAnchorSelectionChanged?.Invoke();
        InvalidateVisual();
    }

    private static string FormatHalfCm(int value) =>
        (value / 2d).ToString("0.##", CultureInfo.InvariantCulture);

    private void DrawSplineVisualCorridor(DrawingContext context, SplineCenterlinePath path)
    {
        if (path.Points.Count < 2) return;
        var width = Math.Max(1.4, path.VisualWidthCm * _scale);
        var pen = new Pen(Brush.Parse(path.VisualColor), width, null,
            PenLineCap.Round, PenLineJoin.Round, miterLimit: 4);
        context.DrawGeometry(null, pen, SplinePathGeometry(path.Points));
    }

    private void DrawSplineCenterline(DrawingContext context, SplineCenterlinePath centerline,
        string color = "#087eae", double thickness = 3.4)
    {
        if (centerline.Points.Count < 2) return;
        var pen = new Pen(Brush.Parse(color), thickness, null, PenLineCap.Round, PenLineJoin.Round, miterLimit: 4);
        context.DrawGeometry(null, pen, SplinePathGeometry(centerline.Points));
    }

    private StreamGeometry SplinePathGeometry(IReadOnlyList<PointHalfCm> points)
    {
        var geometry = new StreamGeometry();
        if (points.Count < 2) return geometry;
        using (var builder = geometry.Open())
        {
            builder.BeginFigure(ToScreen(points[0]), false);
            for (var index = 1; index < points.Count; index++) builder.LineTo(ToScreen(points[index]));
            builder.EndFigure(false);
        }
        return geometry;
    }

    private double ScreenDistanceSquared(PointHalfCm position, Point screenPoint)
    {
        var point = ToScreen(position);
        var dx = point.X - screenPoint.X;
        var dy = point.Y - screenPoint.Y;
        return dx * dx + dy * dy;
    }

    internal int? NearestSplineSpan(string connectionId, Point screenPoint)
    {
        if (_scene == null) return null;
        var anchors = _scene.SplineAnchorPoints.Where(item => item.ConnectionId == connectionId)
            .OrderBy(item => item.AnchorIndex).ToArray();
        var controls = _scene.SplineControlHandles.Where(item => item.ConnectionId == connectionId).ToArray();
        var bestSpan = -1;
        var bestDistance = 18d * 18d;
        for (var spanIndex = 0; spanIndex + 1 < anchors.Length; spanIndex++)
        {
            var start = anchors[spanIndex].Position;
            var end = anchors[spanIndex + 1].Position;
            var first = controls.FirstOrDefault(item => item.SpanIndex == spanIndex && item.ControlPointIndex == 1);
            var second = controls.FirstOrDefault(item => item.SpanIndex == spanIndex && item.ControlPointIndex == 2);
            if (first == null || second == null) continue;
            for (var sample = 0; sample <= 32; sample++)
            {
                var t = sample / 32d;
                var inverse = 1 - t;
                var a = inverse * inverse * inverse;
                var b = 3 * inverse * inverse * t;
                var c = 3 * inverse * t * t;
                var d = t * t * t;
                var x2 = a * start.X2 + b * first.Position.X2 + c * second.Position.X2 + d * end.X2;
                var y2 = a * start.Y2 + b * first.Position.Y2 + c * second.Position.Y2 + d * end.Y2;
                var point = ToScreen(new ViewportPoint(x2 / 2d, y2 / 2d));
                var dx = point.X - screenPoint.X;
                var dy = point.Y - screenPoint.Y;
                var distance = dx * dx + dy * dy;
                if (distance >= bestDistance) continue;
                bestSpan = spanIndex;
                bestDistance = distance;
            }
        }
        return bestSpan < 0 ? null : bestSpan;
    }

    private int NearestVertex(string roomId, Point screenPoint)
    {
        var fill = _scene?.Fills.FirstOrDefault(item => !item.IsCorridor && item.OwnerId == roomId);
        if (fill == null) return -1;
        var best = -1;
        var bestDistance = 20d * 20d;
        for (var index = 0; index < fill.Points.Count; index++)
        {
            var point = ToScreen(fill.Points[index]);
            var dx = point.X - screenPoint.X;
            var dy = point.Y - screenPoint.Y;
            var distance = dx * dx + dy * dy;
            if (distance >= bestDistance) continue;
            best = index;
            bestDistance = distance;
        }
        return best;
    }

    private void DrawGrid(DrawingContext context, MapScene scene)
    {
        var spacing = scene.GridSpacingCm;
        if (_scale * spacing < 12) return;
        var topLeft = ToWorld(new Point(0, 0));
        var bottomRight = ToWorld(new Point(Bounds.Width, Bounds.Height));
        var minX = (int)Math.Floor(Math.Min(topLeft.X, bottomRight.X) / spacing);
        var maxX = (int)Math.Ceiling(Math.Max(topLeft.X, bottomRight.X) / spacing);
        var minY = (int)Math.Floor(Math.Min(topLeft.Y, bottomRight.Y) / spacing);
        var maxY = (int)Math.Ceiling(Math.Max(topLeft.Y, bottomRight.Y) / spacing);
        var pen = new Pen(Brush.Parse(scene.GridColor), 0.8);
        for (var x = minX; x <= maxX && x - minX < 200; x++)
        {
            var screenX = ToScreen(new PointCm(x * spacing, 0)).X;
            context.DrawLine(pen, new Point(screenX, 0), new Point(screenX, Bounds.Height));
        }
        for (var y = minY; y <= maxY && y - minY < 200; y++)
        {
            var screenY = ToScreen(new PointCm(0, y * spacing)).Y;
            context.DrawLine(pen, new Point(0, screenY), new Point(Bounds.Width, screenY));
        }
    }

    private StreamGeometry PolygonGeometry(IReadOnlyList<PointCm> points)
    {
        if (points.Count < 3) return new StreamGeometry();
        var geometry = new StreamGeometry();
        using (var builder = geometry.Open())
        {
            builder.BeginFigure(ToScreen(points[0]), true);
            for (var i = 1; i < points.Count; i++) builder.LineTo(ToScreen(points[i]));
            builder.EndFigure(true);
        }
        return geometry;
    }

    private Point ToScreen(PointCm point) => ToScreen(new ViewportPoint(point.X, point.Y));

    private Point ToScreen(PointHalfCm point) =>
        ToScreen(new ViewportPoint(point.X2 / 2d, point.Y2 / 2d));

    private Point ToScreen(ViewportPoint localPoint)
    {
        if (!SnapshotViewportTransform().TryProject(localPoint, out var projected))
            throw new InvalidOperationException("MapCanvas could not project a finite authored coordinate.");
        return new Point(projected.X, projected.Y);
    }

    internal Point ToWorld(Point screen)
    {
        if (!SnapshotViewportTransform().TryUnproject(new ViewportPoint(screen.X, screen.Y), out var local))
            throw new InvalidOperationException("MapCanvas could not unproject a finite viewport coordinate.");
        return new Point(local.X, local.Y);
    }

    private ViewportTransform SnapshotViewportTransform() => new(
        new ViewportPoint(_centerX, _centerY),
        new ViewportPoint(Bounds.Width / 2, Bounds.Height / 2),
        new ViewportPoint(_panX, _panY),
        _scale,
        ViewportYDirection.Up);

    private static PointCm Snap(Point world) => new(
        checked((int)(Math.Round(world.X / 50d, MidpointRounding.AwayFromZero) * 50)),
        checked((int)(Math.Round(world.Y / 50d, MidpointRounding.AwayFromZero) * 50)));

    private static PointHalfCm ToHalfWorld(Point world) => new(
        checked((int)Math.Round(world.X * 2d, MidpointRounding.AwayFromZero)),
        checked((int)Math.Round(world.Y * 2d, MidpointRounding.AwayFromZero)));

    private static string ToolHint(EditorMapTool tool) => tool switch
    {
        EditorMapTool.CreateRoom => "Drag empty map space to create a room. Middle-drag pans; wheel zooms.",
        EditorMapTool.MoveRoom => "Drag a room to move it. Middle-drag pans; wheel zooms.",
        EditorMapTool.EditVertices => "Drag room vertices or select a passage, then drag an orange portal handle toward another wall. Middle-drag pans.",
        EditorMapTool.EditCorridor => "Drag an orthogonal corridor route handle to reshape the path. Middle-drag pans; wheel zooms.",
        EditorMapTool.ResizeRoom => "Drag a rectangular room corner to resize it. Middle-drag pans; wheel zooms.",
        EditorMapTool.ConnectRooms => "Click two different rooms to connect them. Middle-drag pans; wheel zooms.",
        EditorMapTool.EditSpline => "Click an anchor to select it, then drag intermediate anchors or tangent handles. Portal endpoints stay fixed. Middle-drag pans; wheel zooms.",
        _ => "Click a room to select it. Middle-drag pans; wheel zooms."
    };

    private static void DrawCenteredText(DrawingContext context, string text, double size, IBrush color, double centerX, double centerY)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default), size, color);
        context.DrawText(formatted, new Point(centerX - formatted.Width / 2, centerY - formatted.Height / 2));
    }

    private static void DrawText(DrawingContext context, string text, double size, IBrush color, Point origin)
    {
        var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default), size, color);
        context.DrawText(formatted, origin);
    }
}
