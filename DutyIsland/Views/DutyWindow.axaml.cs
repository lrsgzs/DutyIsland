using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using DutyIsland.Models;
using DutyIsland.ViewModels;

namespace DutyIsland.Views;

public partial class DutyWindow : Window
{
    private const double MouseDragThreshold = 4;
    private const double TouchDragThreshold = 16;

    private bool _pendingDrag;
    private bool _isDragging;
    private bool _dragByMouse;
    private IPointer? _dragPointer;
    private PixelPoint _pressScreenPoint;
    private PixelPoint _dragStartPosition;

    public DutyWindow()
    {
        InitializeComponent();
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];

        AddHandler(PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(PointerCaptureLostEvent, OnPointerCaptureLost, RoutingStrategies.Tunnel, handledEventsToo: true);

        SizeChanged += (_, _) => ClampPositionToWorkingArea();
    }

    private DutyWindowSettings? Settings => (DataContext as DutyWindowViewModel)?.Settings;

    private bool CanDrag => Settings is { AllowDrag: true, ClickThrough: false };

    private double Scaling => RenderScaling > 0 ? RenderScaling : 1.0;

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!CanDrag || !IsPrimaryContact(e))
        {
            return;
        }

        _pendingDrag = true;
        _isDragging = false;
        _dragByMouse = e.Pointer.Type == PointerType.Mouse;
        _dragPointer = e.Pointer;
        _pressScreenPoint = Position + ToPixelPoint(e.GetPosition(this));
        _dragStartPosition = Position;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (!_pendingDrag || !ReferenceEquals(e.Pointer, _dragPointer))
        {
            return;
        }

        if (_dragByMouse && !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var wasDragging = _isDragging;
            EndDrag(e.Pointer);
            if (wasDragging)
            {
                SavePosition();
            }
            return;
        }

        var pointerPosition = Position + ToPixelPoint(e.GetPosition(this));
        var deltaX = pointerPosition.X - _pressScreenPoint.X;
        var deltaY = pointerPosition.Y - _pressScreenPoint.Y;

        var threshold = (_dragByMouse ? MouseDragThreshold : TouchDragThreshold) * Scaling;
        if (!_isDragging && Math.Abs(deltaX) < threshold && Math.Abs(deltaY) < threshold)
        {
            return;
        }

        if (!_isDragging)
        {
            _isDragging = true;
            e.Pointer.Capture(this);
        }

        e.Handled = true;
        Position = ClampToWorkingArea(
            new PixelPoint(_dragStartPosition.X + deltaX, _dragStartPosition.Y + deltaY),
            pointerPosition);
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_pendingDrag || !ReferenceEquals(e.Pointer, _dragPointer))
        {
            return;
        }

        var wasDragging = _isDragging;
        EndDrag(e.Pointer);

        if (!wasDragging)
        {
            return;
        }

        e.Handled = true;
        SavePosition();
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (!_pendingDrag || !ReferenceEquals(e.Pointer, _dragPointer))
        {
            return;
        }

        var wasDragging = _isDragging;
        EndDrag(e.Pointer);

        if (wasDragging)
        {
            SavePosition();
        }
    }

    private void EndDrag(IPointer pointer)
    {
        _pendingDrag = false;
        _isDragging = false;
        _dragPointer = null;
        pointer.Capture(null);
    }

    private bool IsPrimaryContact(PointerPressedEventArgs e)
    {
        return e.Pointer.Type is PointerType.Touch or PointerType.Pen
               || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
    }

    private PixelPoint ToPixelPoint(Point point)
    {
        return new PixelPoint(
            (int)Math.Round(point.X * Scaling),
            (int)Math.Round(point.Y * Scaling));
    }

    private PixelPoint ClampToWorkingArea(PixelPoint requestedPosition, PixelPoint? pointerScreenPosition = null)
    {
        if (!IsVisible)
        {
            return requestedPosition;
        }

        var width = Math.Max(1, (int)Math.Ceiling(Bounds.Width * Scaling));
        var height = Math.Max(1, (int)Math.Ceiling(Bounds.Height * Scaling));

        var screen = (pointerScreenPosition is { } pointer
                         ? Screens.ScreenFromPoint(pointer)
                         : null)
                     ?? Screens.ScreenFromPoint(new PixelPoint(
                         requestedPosition.X + width / 2,
                         requestedPosition.Y + height / 2))
                     ?? Screens.ScreenFromPoint(Position)
                     ?? Screens.Primary;

        if (screen is null)
        {
            return requestedPosition;
        }

        var area = screen.WorkingArea;
        return new PixelPoint(
            Math.Clamp(requestedPosition.X, area.X, Math.Max(area.X, area.Right - width)),
            Math.Clamp(requestedPosition.Y, area.Y, Math.Max(area.Y, area.Bottom - height)));
    }

    public void ClampPositionToWorkingArea()
    {
        if (!IsVisible)
        {
            return;
        }

        Position = ClampToWorkingArea(Position);
    }

    public void LimitSizeToWorkingArea()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null)
        {
            return;
        }

        var area = screen.WorkingArea;
        MaxWidth = Math.Max(240, area.Width / Scaling - 32);
        MaxHeight = Math.Max(160, area.Height / Scaling - 32);
    }

    public void CenterOnScreen()
    {
        if (Screens.Primary is not { } screen)
        {
            return;
        }

        var width = Math.Max(1, (int)Math.Ceiling(Bounds.Width * Scaling));
        var height = Math.Max(1, (int)Math.Ceiling(Bounds.Height * Scaling));
        var area = screen.WorkingArea;

        Position = new PixelPoint(
            area.X + Math.Max(0, (area.Width - width) / 2),
            area.Y + Math.Max(0, (area.Height - height) / 2));
    }

    public void ApplyWindowOpacity(double opacity)
    {
        WindowBackground.Opacity = Math.Clamp(opacity, 0.2, 1.0);
    }

    private void SavePosition()
    {
        if (Settings is null)
        {
            return;
        }

        Settings.WindowX = Position.X;
        Settings.WindowY = Position.Y;
    }
}
