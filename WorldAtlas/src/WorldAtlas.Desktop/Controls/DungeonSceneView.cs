using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Dungeon.Core;
using Simulation.Ui.Viewport;
using WorldAtlas.Desktop.Dungeon;

namespace WorldAtlas.Desktop.Controls;

public sealed class DungeonSceneView : Control
{
    private static readonly Typeface LabelTypeface = new(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
    private static readonly SolidColorBrush SelectionBrush = new(Color.Parse("#F1D28A"));
    private static readonly Pen SelectionPen = new(SelectionBrush, 3d);

    private DungeonViewerSnapshot? _snapshot;
    private DungeonElementKey? _selectedElement;
    private ViewportTransform _camera;
    private bool _cameraReady;
    private bool _fitPending = true;
    private bool _panning;
    private Point _previousPointer;

    public DungeonSceneView()
    {
        Focusable = true;
        ClipToBounds = true;
        SizeChanged += (_, _) =>
        {
            if (_fitPending)
            {
                FitToView();
            }
            else if (_cameraReady)
            {
                _camera = _camera with { ViewportCenter = ViewportCenter };
            }

            InvalidateVisual();
        };
    }

    public event Action<DungeonElementKey?>? SelectionChanged;

    public DungeonViewerSnapshot? Snapshot => _snapshot;

    public DungeonElementKey? SelectedElement => _selectedElement;

    public double Scale => _cameraReady ? _camera.Scale : 0d;

    public ViewportPoint Pan => _cameraReady ? _camera.Pan : default;

    public ViewportTransform Camera => _camera;

    public void SetSnapshot(DungeonViewerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _snapshot = snapshot;
        _selectedElement = null;
        _fitPending = true;
        _cameraReady = false;
        if (Bounds.Width > 0d && Bounds.Height > 0d)
        {
            FitToView();
        }

        SelectionChanged?.Invoke(null);
        InvalidateVisual();
    }

    public void SetSelection(DungeonElementKey? key)
    {
        if (key is not null && (_snapshot is null
            || !StringComparer.Ordinal.Equals(key.SnapshotKey, _snapshot.CanonicalDigest)
            || !_snapshot.SelectionItems.Any(item => item.Key == key)))
        {
            key = null;
        }

        if (_selectedElement == key)
        {
            return;
        }

        _selectedElement = key;
        InvalidateVisual();
    }

    public void FitToView()
    {
        if (_snapshot is null || Bounds.Width <= 0d || Bounds.Height <= 0d)
        {
            _fitPending = true;
            return;
        }

        var bounds = _snapshot.VisibleBounds;
        var widthCm = Math.Max(1d, bounds.Width);
        var heightCm = Math.Max(1d, bounds.Height);
        var horizontalMargin = Math.Min(24d, Bounds.Width / 4d);
        var verticalMargin = Math.Min(24d, Bounds.Height / 4d);
        var availableWidth = Math.Max(1d, Bounds.Width - 2d * horizontalMargin);
        var availableHeight = Math.Max(1d, Bounds.Height - 2d * verticalMargin);
        var requestedScale = Math.Min(availableWidth / widthCm, availableHeight / heightCm);
        var scale = Math.Clamp(requestedScale, 1e-9d, 0.5d);

        _camera = new ViewportTransform(
            new ViewportPoint(bounds.CenterX, bounds.CenterY),
            ViewportCenter,
            new ViewportPoint(0d, 0d),
            scale,
            ViewportYDirection.Up);
        _cameraReady = true;
        _fitPending = false;
        InvalidateVisual();
    }

    public void ZoomFromCenter(double factor) =>
        ZoomAt(new Point(Bounds.Width / 2d, Bounds.Height / 2d), factor);

    public Point ProjectLocalPoint(double xCm, double yCm)
    {
        EnsureViewportCenter();
        return _cameraReady && _camera.TryProject(new ViewportPoint(xCm, yCm), out var point)
            ? new Point(point.X, point.Y)
            : new Point(double.NaN, double.NaN);
    }

    public bool TryUnproject(Point viewportPoint, out ViewportPoint localPoint)
    {
        EnsureViewportCenter();
        localPoint = default;
        return _cameraReady
            && _camera.TryUnproject(new ViewportPoint(viewportPoint.X, viewportPoint.Y), out localPoint);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var scene = _snapshot?.Scene;
        if (_snapshot is null || scene is null)
        {
            context.FillRectangle(new SolidColorBrush(Color.Parse("#121A24")), new Rect(Bounds.Size));
            return;
        }

        EnsureViewportCenter();
        context.FillRectangle(BrushFor(scene.Background), new Rect(Bounds.Size));
        using (context.PushClip(new Rect(Bounds.Size)))
        {
            DrawGrid(context, scene);
            foreach (var fill in scene.Fills)
            {
                if (TryCreateGeometry(fill.Points, out var geometry))
                {
                    context.DrawGeometry(BrushFor(fill.Color), null, geometry);
                }
            }

            DrawSelectedOutline(context, scene);
            foreach (var wall in scene.Walls)
            {
                if (TryProject(wall.A, out var a) && TryProject(wall.B, out var b))
                {
                    context.DrawLine(new Pen(BrushFor(wall.Color), 1.35d), a, b);
                }
            }

            foreach (var door in scene.Doors)
            {
                if (TryProject(door.A, out var a) && TryProject(door.B, out var b))
                {
                    context.DrawLine(new Pen(BrushFor(door.Color), 4d), a, b);
                }
            }

            foreach (var label in scene.Labels)
            {
                DrawLabel(context, label);
            }
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsMiddleButtonPressed)
        {
            _panning = true;
            _previousPointer = e.GetPosition(this);
            e.Pointer.Capture(this);
            e.Handled = true;
            return;
        }

        if (properties.IsLeftButtonPressed)
        {
            Focus();
            SelectAt(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!_panning)
        {
            return;
        }

        var current = e.GetPosition(this);
        var next = new ViewportPoint(
            _camera.Pan.X + current.X - _previousPointer.X,
            _camera.Pan.Y + current.Y - _previousPointer.Y);
        if (double.IsFinite(next.X) && double.IsFinite(next.Y))
        {
            _camera = _camera with { Pan = next };
            InvalidateVisual();
        }

        _previousPointer = current;
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_panning)
        {
            _panning = false;
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _panning = false;
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        ZoomAt(e.GetPosition(this), e.Delta.Y > 0d ? 1.12d : 1d / 1.12d);
        e.Handled = true;
    }

    private void ZoomAt(Point anchor, double factor)
    {
        if (!_cameraReady || !double.IsFinite(factor) || factor <= 0d)
        {
            return;
        }

        EnsureViewportCenter();
        var nextScale = Math.Clamp(_camera.Scale * factor, 1e-9d, 0.8d);
        // TryReanchor is required even when clamping leaves the scale unchanged.
        if (_camera.TryReanchor(nextScale, new ViewportPoint(anchor.X, anchor.Y), out var next))
        {
            _camera = next;
            InvalidateVisual();
        }
    }

    private void SelectAt(Point viewportPoint)
    {
        if (_snapshot is null || !TryUnproject(viewportPoint, out var local))
        {
            SetSelection(null);
            SelectionChanged?.Invoke(null);
            return;
        }

        var roomId = SceneHitTest.RoomAt(_snapshot.Scene, local.X, local.Y);
        DungeonElementKey? key = roomId is not null
            ? new DungeonElementKey(_snapshot.CanonicalDigest, DungeonElementKind.Room, roomId)
            : SceneHitTest.PassageCandidatesAt(_snapshot.Scene, local.X, local.Y, 0d)
                .FirstOrDefault() is { } connectionId
                ? new DungeonElementKey(_snapshot.CanonicalDigest, DungeonElementKind.Passage, connectionId)
                : null;

        SetSelection(key);
        SelectionChanged?.Invoke(key);
    }

    private void DrawGrid(DrawingContext context, MapScene scene)
    {
        if (!_cameraReady || scene.GridSpacingCm <= 0 || scene.GridSpacingCm * _camera.Scale < 24d
            || !TryUnproject(new Point(0d, 0d), out var topLeft)
            || !TryUnproject(new Point(Bounds.Width, Bounds.Height), out var bottomRight))
        {
            return;
        }

        var spacing = (double)scene.GridSpacingCm;
        var minX = Math.Min(topLeft.X, bottomRight.X);
        var maxX = Math.Max(topLeft.X, bottomRight.X);
        var minY = Math.Min(topLeft.Y, bottomRight.Y);
        var maxY = Math.Max(topLeft.Y, bottomRight.Y);
        var gridPen = new Pen(BrushFor(scene.GridColor), 0.65d);

        var firstX = Math.Floor(minX / spacing) * spacing;
        var verticalCount = (int)Math.Clamp(Math.Ceiling((maxX - firstX) / spacing) + 1d, 0d, 256d);
        for (var index = 0; index < verticalCount; index++)
        {
            var x = firstX + index * spacing;
            if (TryProject(x, minY, out var a) && TryProject(x, maxY, out var b))
            {
                context.DrawLine(gridPen, a, b);
            }
        }

        var firstY = Math.Floor(minY / spacing) * spacing;
        var horizontalCount = (int)Math.Clamp(Math.Ceiling((maxY - firstY) / spacing) + 1d, 0d, 256d);
        for (var index = 0; index < horizontalCount; index++)
        {
            var y = firstY + index * spacing;
            if (TryProject(minX, y, out var a) && TryProject(maxX, y, out var b))
            {
                context.DrawLine(gridPen, a, b);
            }
        }
    }

    private void DrawSelectedOutline(DrawingContext context, MapScene scene)
    {
        if (_selectedElement is null)
        {
            return;
        }

        foreach (var fill in scene.Fills)
        {
            var matches = _selectedElement.Kind switch
            {
                DungeonElementKind.Room => !fill.IsCorridor
                                           && StringComparer.Ordinal.Equals(fill.OwnerId, _selectedElement.ElementId),
                DungeonElementKind.Passage => fill.IsCorridor
                                              && StringComparer.Ordinal.Equals(fill.ConnectionId, _selectedElement.ElementId),
                _ => false
            };
            if (matches && TryCreateGeometry(fill.Points, out var geometry))
            {
                context.DrawGeometry(null, SelectionPen, geometry);
            }
        }
    }

    private void DrawLabel(DrawingContext context, RoomLabel label)
    {
        if (!TryProject(label.Center, out var center))
        {
            return;
        }

        var maximumWidth = label.MaximumWidthCm * _camera.Scale;
        if (maximumWidth <= 0d || string.IsNullOrWhiteSpace(label.Text))
        {
            return;
        }

        var fontSize = Math.Clamp(maximumWidth / Math.Max(4d, label.Text.Length * 0.58d), 4d, 18d);
        var text = new FormattedText(
            label.Text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            LabelTypeface,
            fontSize,
            BrushFor(label.Color));
        context.DrawText(text, new Point(center.X - text.Width / 2d, center.Y - text.Height / 2d));
    }

    private bool TryCreateGeometry(IReadOnlyList<PointCm> points, out Geometry geometry)
    {
        var stream = new StreamGeometry();
        geometry = stream;
        if (points.Count < 3 || !_cameraReady)
        {
            return false;
        }

        var projected = new Point[points.Count];
        for (var index = 0; index < points.Count; index++)
        {
            if (!TryProject(points[index], out projected[index]))
            {
                return false;
            }
        }

        using (var path = stream.Open())
        {
            path.BeginFigure(projected[0], isFilled: true);
            for (var index = 1; index < projected.Length; index++)
            {
                path.LineTo(projected[index]);
            }

            path.EndFigure(isClosed: true);
        }

        geometry = stream;
        return true;
    }

    private bool TryProject(PointCm point, out Point projected) => TryProject(point.X, point.Y, out projected);

    private bool TryProject(double xCm, double yCm, out Point projected)
    {
        EnsureViewportCenter();
        if (_cameraReady && _camera.TryProject(new ViewportPoint(xCm, yCm), out var point))
        {
            projected = new Point(point.X, point.Y);
            return true;
        }

        projected = default;
        return false;
    }

    private void EnsureViewportCenter()
    {
        if (_cameraReady)
        {
            var center = ViewportCenter;
            if (_camera.ViewportCenter != center)
            {
                _camera = _camera with { ViewportCenter = center };
            }
        }
    }

    private ViewportPoint ViewportCenter => new(Bounds.Width / 2d, Bounds.Height / 2d);

    private static SolidColorBrush BrushFor(string color) => new(Color.Parse(color));
}
