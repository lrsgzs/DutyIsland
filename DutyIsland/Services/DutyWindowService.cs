using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using ClassIsland.Platforms.Abstraction;
using ClassIsland.Platforms.Abstraction.Enums;
using DutyIsland.Enums;
using DutyIsland.Interface.Services;
using DutyIsland.Models;
using DutyIsland.Shared;
using DutyIsland.ViewModels;
using DutyIsland.Views;
using Microsoft.Extensions.Logging;

namespace DutyIsland.Services;

/// <summary>
/// 值日表窗口的显示、层级、位置与点击穿透管理。
/// </summary>
public sealed class DutyWindowService : IDisposable
{
    private readonly ILogger<DutyWindowService> _logger;
    private readonly IDutyPlanService _dutyPlanService;
    private readonly DispatcherTimer _saveTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(250)
    };

    private DutyWindow? _window;
    private DutyWindowViewModel? _viewModel;
    private bool _isShuttingDown;
    private bool _isApplyingLayer;

    private DutyWindowSettings Settings => GlobalConstants.Config!.Data.DutyWindow;

    public bool IsEnabled => Settings.IsEnabled;

    public void ToggleEnabled()
    {
        Settings.IsEnabled = !Settings.IsEnabled;
    }

    public void SetEnabled(bool enabled)
    {
        Settings.IsEnabled = enabled;
    }

    public DutyWindowService(ILogger<DutyWindowService> logger, IDutyPlanService dutyPlanService)
    {
        _logger = logger;
        _dutyPlanService = dutyPlanService;

        NormalizeSettings();
        Settings.PropertyChanged += SettingsOnPropertyChanged;
        _dutyPlanService.WhenRefreshDutyPlan += DutyPlanServiceOnWhenRefreshDutyPlan;
        _saveTimer.Tick += SaveTimerOnTick;

        if (Settings.IsEnabled)
        {
            Dispatcher.UIThread.Post(Show, DispatcherPriority.Loaded);
        }
    }

    private void NormalizeSettings()
    {
        Settings.WindowOpacity = Math.Clamp(Settings.WindowOpacity, 0.2, 1.0);
        Settings.WindowScale = Math.Clamp(Settings.WindowScale, 0.75, 2.0);

        if (Settings.Layer != DutyWindowLayer.Bottom && Settings.ClickThrough)
        {
            Settings.ClickThrough = false;
        }
    }

    private void SettingsOnPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        SaveSoon();

        switch (e.PropertyName)
        {
            case nameof(DutyWindowSettings.IsEnabled):
                if (Settings.IsEnabled)
                {
                    Show();
                }
                else
                {
                    Hide();
                }
                break;

            case nameof(DutyWindowSettings.Layer):
                if (Settings.Layer != DutyWindowLayer.Bottom && Settings.ClickThrough)
                {
                    Settings.ClickThrough = false;
                }
                ApplyLayer();
                break;

            case nameof(DutyWindowSettings.ClickThrough):
                ApplyLayer();
                break;

            case nameof(DutyWindowSettings.WindowOpacity):
                _window?.ApplyWindowOpacity(Settings.WindowOpacity);
                break;

            case nameof(DutyWindowSettings.WindowScale):
                QueueBoundsRefresh();
                break;

            case nameof(DutyWindowSettings.Orientation):
                QueueBoundsRefresh();
                break;

            case nameof(DutyWindowSettings.HiddenTaskGuids):
            case nameof(DutyWindowSettings.ShowTaskName):
            case nameof(DutyWindowSettings.ShowWorkers):
            case nameof(DutyWindowSettings.ConnectorString):
                QueueBoundsRefresh();
                break;
        }
    }

    private void QueueBoundsRefresh()
    {
        Dispatcher.UIThread.Post(() =>
        {
            _window?.LimitSizeToWorkingArea();
            _window?.ClampPositionToWorkingArea();
        }, DispatcherPriority.Background);
    }

    private void DutyPlanServiceOnWhenRefreshDutyPlan(object? sender, EventArgs e)
    {
        if (_window?.IsVisible == true)
        {
            _viewModel?.Refresh();
        }
    }

    public void Show()
    {
        if (_isShuttingDown || !Settings.IsEnabled)
        {
            return;
        }

        if (_window == null)
        {
            _viewModel = new DutyWindowViewModel(_dutyPlanService, Settings);
            _window = new DutyWindow
            {
                DataContext = _viewModel
            };

            _window.Opened += WindowOnOpened;
            _window.Activated += WindowOnActivated;
            _window.Closing += WindowOnClosing;
            _window.Closed += WindowOnClosed;
            _window.PointerPressed += WindowOnPointerPressed;

            RestorePosition();
        }

        if (_window is not { } window)
        {
            return;
        }

        _viewModel?.Refresh();
        window.ApplyWindowOpacity(Settings.WindowOpacity);

        if (!window.IsVisible)
        {
            window.Topmost = Settings.Layer == DutyWindowLayer.Topmost;
            window.Show();
        }

        ApplyLayer();
        ApplyClickThrough();
        Dispatcher.UIThread.Post(
            () => _window?.ClampPositionToWorkingArea(),
            DispatcherPriority.Background);
    }

    public void Hide()
    {
        _window?.Hide();
    }

    public void ResetPosition()
    {
        Settings.WindowX = null;
        Settings.WindowY = null;
        _window?.CenterOnScreen();
        SaveSoon();
    }

    public void CloseForShutdown()
    {
        _isShuttingDown = true;
        _saveTimer.Stop();
        _window?.Close();
    }

    private void RestorePosition()
    {
        if (_window == null || Settings.WindowX is not { } x || Settings.WindowY is not { } y)
        {
            return;
        }

        _window.WindowStartupLocation = WindowStartupLocation.Manual;
        _window.Position = new PixelPoint(x, y);
    }

    private void WindowOnOpened(object? sender, EventArgs e)
    {
        ApplyLayer();
        ApplyClickThrough();
        _window?.ApplyWindowOpacity(Settings.WindowOpacity);
        _window?.LimitSizeToWorkingArea();

        if (Settings.WindowX is null || Settings.WindowY is null)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (_window is { IsVisible: true } && Settings.WindowX is null && Settings.WindowY is null)
                {
                    _window.CenterOnScreen();
                }
            }, DispatcherPriority.Loaded);
        }

        _window?.ClampPositionToWorkingArea();
    }

    private void WindowOnActivated(object? sender, EventArgs e)
    {
        ApplyLayer();
    }

    private void WindowOnPointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        // 无焦点置顶时，点击不会自动把窗口抬回置顶层；这里补一次重设。
        ApplyLayer();
    }

    private void WindowOnClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_isShuttingDown)
        {
            return;
        }

        e.Cancel = true;
        Dispatcher.UIThread.Post(() =>
        {
            Settings.IsEnabled = false;
            Hide();
        }, DispatcherPriority.Background);
    }

    private void WindowOnClosed(object? sender, EventArgs e)
    {
        if (_window != null)
        {
            _window.Opened -= WindowOnOpened;
            _window.Activated -= WindowOnActivated;
            _window.Closing -= WindowOnClosing;
            _window.Closed -= WindowOnClosed;
            _window.PointerPressed -= WindowOnPointerPressed;
        }

        _viewModel?.Dispose();
        _viewModel = null;
        _window = null;

        if (_isShuttingDown)
        {
            Settings.PropertyChanged -= SettingsOnPropertyChanged;
            _dutyPlanService.WhenRefreshDutyPlan -= DutyPlanServiceOnWhenRefreshDutyPlan;
            _saveTimer.Tick -= SaveTimerOnTick;
        }
    }

    private void ApplyLayer()
    {
        if (_window == null || _isApplyingLayer)
        {
            return;
        }

        _isApplyingLayer = true;
        try
        {
            var topmost = Settings.Layer == DutyWindowLayer.Topmost;
            _window.Topmost = topmost;

            var platform = PlatformServices.WindowPlatformService;
            platform.SetWindowFeature(_window, WindowFeatures.Topmost, topmost);
            platform.SetWindowFeature(_window, WindowFeatures.Bottommost, !topmost);
            ApplyClickThrough();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置值日表窗口层级失败");
        }
        finally
        {
            _isApplyingLayer = false;
        }
    }

    private void ApplyClickThrough()
    {
        if (_window == null)
        {
            return;
        }

        var enabled = Settings.Layer == DutyWindowLayer.Bottom && Settings.ClickThrough;

        try
        {
            PlatformServices.WindowPlatformService.SetWindowFeature(
                _window, WindowFeatures.Transparent, enabled);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置值日表窗口点击穿透失败");
        }
    }

    private void SaveSoon()
    {
        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private void SaveTimerOnTick(object? sender, EventArgs e)
    {
        _saveTimer.Stop();
        GlobalConstants.Config?.Save();
    }

    public void Dispose()
    {
        _saveTimer.Stop();
        _saveTimer.Tick -= SaveTimerOnTick;
        Settings.PropertyChanged -= SettingsOnPropertyChanged;
        _dutyPlanService.WhenRefreshDutyPlan -= DutyPlanServiceOnWhenRefreshDutyPlan;

        _isShuttingDown = true;
        _window?.Close();
        _viewModel?.Dispose();
        _viewModel = null;
        _window = null;
    }
}
