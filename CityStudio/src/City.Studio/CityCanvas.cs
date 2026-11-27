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
    private static readonly IBrush LotBrush = new SolidColorBrush(Color.Parse("#DDE7D4"));
    private static readonly IBrush StreetBrush = new SolidColorBrush(Color.Parse("#B9C2CA"));
    private static readonly IBrush BuildingBrush = new SolidColorBrush(Color.Parse("#6C83A7"));
    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.Parse("#D59135"));
    private static readonly IPen BlockPen = new Pen(new SolidColorBrush(Color.Parse("#998F7F")), 1d);
    private static readonly IPen LotPen = new Pen(new SolidColorBrush(Color.Parse("#89917F")), 0.8d);
    private static readonly IPen BuildingPen = new Pen(new SolidColorBrush(Color.Parse("#3E506C")), 1d);
    private static readonly IPen SelectedPen = new Pen(SelectedBrush, 2d);

    private CityDocument? _document;
    private ViewportTransform? _transform;
    private IPointer? _panPointer;
    private Point? _lastPanPoint;

    public event Action<ViewportTransform>? TransformChanged;
    public event Action<string?>? SelectionPicked;

    public CityDocument? Document
    {
        get => _document;
        set
        {
            if (ReferenceEquals(_document, value)) return;
            _document = value;
            _transform = null;
            InvalidateVisual();
        }
    }

    public string? SelectedId { get; set; }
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
        if (_document is null || !CityViewport.TryFit(_document, Bounds.Width, Bounds.Height, out var fit)) return false;
        SetTransform(fit);
        return true;
    }

    public void SetTransform(ViewportTransform? transform)
    {
        _transform = transform;
        if (transform is { } value) TransformChanged?.Invoke(value);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(BackgroundBrush, new Rect(Bounds.Size));
        if (_document is null) return;
        if (_transform is null && !Fit()) return;

        var transform = _transform!.Value;
        foreach (var block in _document.Blocks)
        {
            DrawRect(context, transform, block.Rect, BlockBrush, BlockPen);
        }
        foreach (var lot in _document.Lots)
        {
            DrawRect(context, transform, lot.Rect, LotBrush, LotPen);
        }
        foreach (var street in _document.Streets)
        {
            DrawRect(context, transform, GetStreetSurface(_document, street), StreetBrush, null);
        }
        foreach (var intersection in _document.Intersections)
        {
            DrawRect(context, transform,
                new CityRect(intersection.X - 400, intersection.Y - 400, intersection.X + 400, intersection.Y + 400),
                StreetBrush, null);
        }
        foreach (var building in _document.Buildings)
        {
            DrawRect(context, transform, building.Rect, BuildingBrush, BuildingPen);
            if (StringComparer.Ordinal.Equals(SelectedId, building.Id)) DrawRect(context, transform, building.Rect, null, SelectedPen);
        }

        var selectedStreet = _document.Streets.FirstOrDefault(item => item.Id == SelectedId);
        if (selectedStreet is not null)
        {
            DrawRect(context, transform, GetStreetSurface(_document, selectedStreet), null, SelectedPen);
        }
        var selectedIntersection = _document.Intersections.FirstOrDefault(item => item.Id == SelectedId);
        if (selectedIntersection is not null)
        {
            DrawRect(context, transform,
                new CityRect(selectedIntersection.X - 400, selectedIntersection.Y - 400, selectedIntersection.X + 400, selectedIntersection.Y + 400),
                null, SelectedPen);
        }

        if (SelectedId is not null)
        {
            var selected = _document.Blocks.FirstOrDefault(item => item.Id == SelectedId)?.Rect ??
                           _document.Lots.FirstOrDefault(item => item.Id == SelectedId)?.Rect;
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

        if (_transform is not { } transform || _document is null) return;
        var point = e.GetPosition(this);
        if (transform.TryUnproject(new ViewportPoint(point.X, point.Y), out var world))
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            var selected = CitySelection.Pick(_document, world.X, world.Y);
            SelectionPicked?.Invoke(selected?.Id);
        }
    }

    private void HandlePointerMoved(object? sender, PointerEventArgs e)
    {
        if (_panPointer is null || !ReferenceEquals(e.Pointer, _panPointer) || _lastPanPoint is not { } previous || _transform is not { } transform)
            return;

        var point = e.GetPosition(this);
        if (CityViewport.TryPan(transform, point.X - previous.X, point.Y - previous.Y, out var updated))
        {
            _lastPanPoint = point;
            SetTransform(updated);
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
        if (_transform is not { } transform) return;
        var point = e.GetPosition(this);
        if (CityViewport.TryZoom(transform, e.Delta.Y, new ViewportPoint(point.X, point.Y), out var updated))
        {
            SetTransform(updated);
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
        return street.Id!.StartsWith("h-", StringComparison.Ordinal)
            ? new CityRect(from.X + 400, from.Y - 400, to.X - 400, from.Y + 400)
            : new CityRect(from.X - 400, from.Y + 400, from.X + 400, to.Y - 400);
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
