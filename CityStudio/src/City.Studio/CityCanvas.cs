using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using City.Core;
using Simulation.Ui.Viewport;

namespace City.Studio;

public sealed class CityCanvas : Control
{
    private static readonly IBrush BackgroundBrush = new SolidColorBrush(Color.Parse("#F5F6F7"));
    private static readonly IBrush BlockBrush = new SolidColorBrush(Color.Parse("#E7E2D8"));
    private static readonly IBrush LotBrush = new SolidColorBrush(Color.Parse("#A9C89A"));
    private static readonly IBrush StreetBrush = new SolidColorBrush(Color.Parse("#526575"));
    private static readonly IBrush BuildingBrush = new SolidColorBrush(Color.Parse("#6C83A7"));
    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.Parse("#D59135"));
    private static readonly IPen BlockPen = new Pen(new SolidColorBrush(Color.Parse("#998F7F")), 1d);
    private static readonly IPen LotPen = new Pen(new SolidColorBrush(Color.Parse("#89917F")), 0.8d);
    private static readonly IPen BuildingPen = new Pen(new SolidColorBrush(Color.Parse("#3E506C")), 1d);
    private static readonly IPen SelectedPen = new Pen(SelectedBrush, 2d);

    private CitySnapshot? _snapshot;
    private ViewportTransform? _transform;
    private IPointer? _panPointer;
    private Point? _lastPanPoint;

    public event Action<CitySnapshot, ViewportTransform>? TransformChanged;
    public event Action<CitySnapshot, string?>? SelectionPicked;

    public CitySnapshot? Snapshot
    {
        get => _snapshot;
        set
        {
            if (ReferenceEquals(_snapshot, value)) return;
            _snapshot = value;
            _transform = null;
            ClearPan();
            InvalidateVisual();
        }
    }

    public CityDocument? Document => _snapshot?.Document;
    public string? SelectedId { get; set; }
    internal CityParcelPreview? ParcelPreview { get; set; }
    public ViewportTransform? Transform => _transform;

    public CityCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        PointerPressed += HandlePointerPressed;
        PointerMoved += HandlePointerMoved;
        PointerReleased += HandlePointerReleased;
        PointerCaptureLost += (_, _) => ClearPan();
        PointerWheelChanged += HandleWheel;
    }

    public bool Fit()
    {
        if (_snapshot is not { } snapshot || !CityViewport.TryFit(snapshot.Document, Bounds.Width, Bounds.Height, out var fit)) return false;
        return SetTransform(snapshot, fit);
    }

    public bool SetTransform(CitySnapshot expectedSnapshot, ViewportTransform? transform)
    {
        if (!ReferenceEquals(_snapshot, expectedSnapshot)) return false;
        _transform = transform;
        if (transform is { } value) TransformChanged?.Invoke(expectedSnapshot, value);
        InvalidateVisual();
        return true;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(BackgroundBrush, new Rect(Bounds.Size));
        var document = _snapshot?.Document;
        if (document is null) return;
        if (_transform is null && !Fit()) return;

        var transform = _transform!.Value;
        DrawScene(context, document, transform, SelectedId, CityMapLayers.All);
        if (ParcelPreview is { } preview && ReferenceEquals(preview.Snapshot, _snapshot))
        {
            var affectedLots = preview.AffectedLots.ToHashSet(StringComparer.Ordinal);
            foreach (var lot in preview.Snapshot.Document.Lots.Where(x => affectedLots.Contains(x.Id!)))
                DrawRect(context, _transform!.Value, lot.Rect, null, new Pen(new SolidColorBrush(Color.Parse("#E03030")), 3d));
            var affectedBuildings = preview.AffectedBuildings.ToHashSet(StringComparer.Ordinal);
            foreach (var building in preview.Snapshot.Document.Buildings.Where(x => affectedBuildings.Contains(x.Id!)))
                DrawRect(context, _transform!.Value, building.Rect, null, new Pen(new SolidColorBrush(Color.Parse("#E03030")), 3d));
            DrawRect(context, transform, preview.Candidate, null, new Pen(new SolidColorBrush(Color.Parse("#D020A0")), 3d));
        }
    }

    internal static void DrawScene(DrawingContext context, CityDocument document, ViewportTransform transform, string? selectedId, CityMapLayers layers, Action<string, CityRect, Rect>? observe = null)
    {
        void DrawRect(DrawingContext dc, ViewportTransform view, CityRect world, IBrush? brush, IPen? pen)
        {
            if (observe is not null && view.TryProject(new ViewportPoint(world.XMin, world.YMax), out var a) &&
                view.TryProject(new ViewportPoint(world.XMax, world.YMin), out var b))
            {
                var layer = ReferenceEquals(brush, BlockBrush) ? "Blocks" :
                    ReferenceEquals(brush, LotBrush) ? "Lots" :
                    ReferenceEquals(brush, StreetBrush) ? "Streets" :
                    ReferenceEquals(brush, BuildingBrush) ? "Buildings" : "Selection";
                observe(layer, world, new Rect(a.X, a.Y, b.X - a.X, b.Y - a.Y));
            }
            CityCanvas.DrawRect(dc, view, world, brush, pen);
        }
        foreach (var block in layers.HasFlag(CityMapLayers.Blocks) ? document.Blocks : Array.Empty<CityBlock>())
        {
            DrawRect(context, transform, block.Rect, BlockBrush, BlockPen);
        }
        foreach (var lot in layers.HasFlag(CityMapLayers.Lots) ? document.Lots : Array.Empty<CityLot>())
        {
            DrawRect(context, transform, lot.Rect, LotBrush, LotPen);
        }
        foreach (var street in layers.HasFlag(CityMapLayers.Streets) ? document.Streets : Array.Empty<CityStreet>())
        {
            DrawRect(context, transform, GetStreetSurface(document, street), StreetBrush, null);
        }
        foreach (var intersection in layers.HasFlag(CityMapLayers.Streets) ? document.Intersections : Array.Empty<CityIntersection>())
        {
            DrawRect(context, transform,
                new CityRect(intersection.X - 400, intersection.Y - 400, intersection.X + 400, intersection.Y + 400),
                StreetBrush, null);
        }
        foreach (var building in layers.HasFlag(CityMapLayers.Buildings) ? document.Buildings : Array.Empty<CityBuilding>())
        {
            DrawRect(context, transform, building.Rect, BuildingBrush, BuildingPen);
            if (StringComparer.Ordinal.Equals(selectedId, building.Id)) DrawRect(context, transform, building.Rect, null, SelectedPen);
        }

        var selectedStreet = document.Streets.FirstOrDefault(item => item.Id == selectedId);
        if (selectedStreet is not null)
        {
            DrawRect(context, transform, GetStreetSurface(document, selectedStreet), null, SelectedPen);
        }
        var selectedIntersection = document.Intersections.FirstOrDefault(item => item.Id == selectedId);
        if (selectedIntersection is not null)
        {
            DrawRect(context, transform,
                new CityRect(selectedIntersection.X - 400, selectedIntersection.Y - 400, selectedIntersection.X + 400, selectedIntersection.Y + 400),
                null, SelectedPen);
        }

        if (selectedId is not null)
        {
            var selected = document.Blocks.FirstOrDefault(item => item.Id == selectedId)?.Rect ??
                           document.Lots.FirstOrDefault(item => item.Id == selectedId)?.Rect;
            if (selected is { } rect) DrawRect(context, transform, rect, null, SelectedPen);
        }
    }

    private void HandlePointerPressed(object? sender, PointerPressedEventArgs e)
    {
        Focus();
        if (e.GetCurrentPoint(this).Properties.IsMiddleButtonPressed)
        {
            _panPointer = e.Pointer;
            _lastPanPoint = e.GetPosition(this);
            e.Pointer.Capture(this);
            e.Handled = true;
            return;
        }

        if (_transform is not { } transform || _snapshot is not { } snapshot) return;
        var point = e.GetPosition(this);
        if (transform.TryUnproject(new ViewportPoint(point.X, point.Y), out var world))
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            var selected = CitySelection.Pick(snapshot, world.X, world.Y);
            SelectionPicked?.Invoke(snapshot, selected?.Id);
        }
    }

    private void HandlePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_panPointer is null || !ReferenceEquals(e.Pointer, _panPointer) || _lastPanPoint is not { } previous ||
            _transform is not { } transform || _snapshot is not { } snapshot)
            return;

        var point = e.GetPosition(this);
        if (CityViewport.TryPan(transform, point.X - previous.X, point.Y - previous.Y, out var updated))
        {
            _lastPanPoint = point;
            SetTransform(snapshot, updated);
        }
    }

    private void HandlePointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_panPointer is null || !ReferenceEquals(e.Pointer, _panPointer)) return;
        e.Pointer.Capture(null);
        ClearPan();
    }

    private void HandleWheel(object? sender, PointerWheelEventArgs e)
    {
        if (_transform is not { } transform || _snapshot is not { } snapshot) return;
        var point = e.GetPosition(this);
        if (CityViewport.TryZoom(transform, e.Delta.Y, new ViewportPoint(point.X, point.Y), out var updated))
        {
            SetTransform(snapshot, updated);
            e.Handled = true;
        }
    }

    private void ClearPan()
    {
        _panPointer = null;
        _lastPanPoint = null;
    }

    private static CityRect GetStreetSurface(CityDocument document, CityStreet street)
    {
        var points = document.Intersections.ToDictionary(item => item.Id!, StringComparer.Ordinal);
        var from = points[street.FromId!];
        var to = points[street.ToId!];
        return CitySelection.GetStreetSurface(street, from, to);
    }

    private static void DrawRect(DrawingContext context, ViewportTransform transform, CityRect world, IBrush? brush, IPen? pen)
    {
        if (!transform.TryProject(new ViewportPoint(world.XMin, world.YMax), out var topLeft) ||
            !transform.TryProject(new ViewportPoint(world.XMax, world.YMin), out var bottomRight)) return;
        var rect = new Rect(topLeft.X, topLeft.Y, bottomRight.X - topLeft.X, bottomRight.Y - topLeft.Y);
        if (rect.Width < 0 || rect.Height < 0) return;
        context.DrawRectangle(brush, pen, rect);
    }
}
