using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using City.Core;
using Simulation.Ui.Viewport;
using WorldAtlas.Desktop.City;

namespace WorldAtlas.Desktop.Controls;

public sealed class CitySceneView : Control
{
    private static readonly IBrush BackgroundBrush = new SolidColorBrush(Color.Parse("#F5F6F7"));
    private static readonly IBrush BlockBrush = new SolidColorBrush(Color.Parse("#E7E2D8"));
    private static readonly IBrush LotBrush = new SolidColorBrush(Color.Parse("#DDE7D4"));
    private static readonly IBrush StreetBrush = new SolidColorBrush(Color.Parse("#B9C2CA"));
    private static readonly IBrush BuildingBrush = new SolidColorBrush(Color.Parse("#6C83A7"));
    private static readonly IPen BlockPen = new Pen(new SolidColorBrush(Color.Parse("#998F7F")), 1d);
    private static readonly IPen LotPen = new Pen(new SolidColorBrush(Color.Parse("#89917F")), 0.8d);
    private static readonly IPen BuildingPen = new Pen(new SolidColorBrush(Color.Parse("#3E506C")), 1d);
    private static readonly IPen SelectedPen = new Pen(new SolidColorBrush(Color.Parse("#D59135")), 2d);

    private CityViewerSnapshot? _snapshot;
    private CityElementKey? _selectedElement;
    private ViewportTransform _camera;
    private bool _cameraReady;
    private bool _fitPending = true;
    private bool _panning;
    private Point _previousPointer;

    public CitySceneView()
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

    public event Action<CityElementKey?>? SelectionChanged;

    public CityViewerSnapshot? Snapshot => _snapshot;
    public CityElementKey? SelectedElement => _selectedElement;
    public double Scale => _cameraReady ? _camera.Scale : 0d;
    public ViewportPoint Pan => _cameraReady ? _camera.Pan : default;
    public ViewportTransform Camera => _camera;

    public void SetSnapshot(CityViewerSnapshot snapshot)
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

    public void SetSelection(CityElementKey? key)
    {
        if (key is not null && (_snapshot is null
            || key.Value.Snapshot != _snapshot.Identity
            || !_snapshot.SelectionItems.Any(item => item.Key == key.Value)))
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

    public bool FitToView()
    {
        if (_snapshot is null || Bounds.Width <= 0d || Bounds.Height <= 0d)
        {
            _fitPending = true;
            return false;
        }

        var bounds = _snapshot.MapBounds;
        var width = (double)bounds.XMax;
        var height = (double)bounds.YMax;
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0d || height <= 0d)
        {
            _fitPending = true;
            return false;
        }

        var paddingX = Math.Min(24d, Bounds.Width / 4d);
        var paddingY = Math.Min(24d, Bounds.Height / 4d);
        var availableWidth = Bounds.Width - 2d * paddingX;
        var availableHeight = Bounds.Height - 2d * paddingY;
        var scale = Math.Min(0.5d, Math.Min(availableWidth / width, availableHeight / height));
        if (!double.IsFinite(scale) || scale <= 0d)
        {
            _fitPending = true;
            return false;
        }

        _camera = new ViewportTransform(
            new ViewportPoint(width / 2d, height / 2d),
            ViewportCenter,
            new ViewportPoint(0d, 0d),
            scale,
            ViewportYDirection.Up);
        _cameraReady = true;
        _fitPending = false;
        InvalidateVisual();
        return true;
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
        context.FillRectangle(BackgroundBrush, new Rect(Bounds.Size));
        if (_snapshot is null)
        {
            return;
        }

        EnsureViewportCenter();
        if (!_cameraReady)
        {
            return;
        }

        using (context.PushClip(new Rect(Bounds.Size)))
        {
            foreach (var shape in _snapshot.SceneShapes)
            {
                DrawShape(context, shape, selected: false);
            }

            if (_selectedElement is { } selected
                && selected.Snapshot == _snapshot.Identity
                && _snapshot.SceneShapes.FirstOrDefault(shape => shape.Kind == selected.Kind && StringComparer.Ordinal.Equals(shape.Id, selected.Id)) is { } selectedShape)
            {
                DrawShape(context, selectedShape, selected: true);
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
        if (!_panning || !_cameraReady)
        {
            return;
        }

        var current = e.GetPosition(this);
        var next = new ViewportPoint(
            _camera.Pan.X + current.X - _previousPointer.X,
            _camera.Pan.Y + current.Y - _previousPointer.Y);
        var candidate = _camera with { Pan = next };
        if (double.IsFinite(next.X) && double.IsFinite(next.Y)
            && candidate.TryProject(candidate.LocalOrigin, out _))
        {
            _camera = candidate;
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
        ZoomAt(e.GetPosition(this), Math.Pow(1.12d, e.Delta.Y));
        e.Handled = true;
    }

    private void ZoomAt(Point anchor, double factor)
    {
        if (!_cameraReady || !double.IsFinite(factor) || factor <= 0d)
        {
            return;
        }

        EnsureViewportCenter();
        var requested = _camera.Scale * factor;
        if (!double.IsFinite(requested))
        {
            requested = factor > 1d ? 0.8d : 1e-9d;
        }

        var nextScale = Math.Clamp(requested, 1e-9d, 0.8d);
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

        var selected = _snapshot.Pick(local.X, local.Y);
        SetSelection(selected);
        SelectionChanged?.Invoke(selected);
    }

    private void DrawShape(DrawingContext context, CitySceneShape shape, bool selected)
    {
        if (!TryCreateRect(shape.Bounds, out var rect))
        {
            return;
        }

        var (brush, pen) = shape.Kind switch
        {
            CityElementKind.Block => (BlockBrush, BlockPen),
            CityElementKind.Lot => (LotBrush, LotPen),
            CityElementKind.Street or CityElementKind.Intersection => (StreetBrush, (IPen?)null),
            CityElementKind.Building => (BuildingBrush, BuildingPen),
            _ => ((IBrush?)null, (IPen?)null)
        };

        context.DrawRectangle(selected ? null : brush, selected ? SelectedPen : pen, rect);
    }

    private bool TryCreateRect(CityRect bounds, out Rect rect)
    {
        rect = default;
        if (!TryProject(bounds.XMin, bounds.YMax, out var topLeft)
            || !TryProject(bounds.XMax, bounds.YMin, out var bottomRight))
        {
            return false;
        }

        var width = bottomRight.X - topLeft.X;
        var height = bottomRight.Y - topLeft.Y;
        if (!double.IsFinite(width) || !double.IsFinite(height) || width < 0d || height < 0d)
        {
            return false;
        }

        rect = new Rect(topLeft.X, topLeft.Y, width, height);
        return true;
    }

    private bool TryProject(double x, double y, out Point point)
    {
        EnsureViewportCenter();
        if (_cameraReady && _camera.TryProject(new ViewportPoint(x, y), out var projected))
        {
            point = new Point(projected.X, projected.Y);
            return true;
        }

        point = default;
        return false;
    }

    private void EnsureViewportCenter()
    {
        if (_cameraReady && _camera.ViewportCenter != ViewportCenter)
        {
            _camera = _camera with { ViewportCenter = ViewportCenter };
        }
    }

    private ViewportPoint ViewportCenter => new(Bounds.Width / 2d, Bounds.Height / 2d);

}
