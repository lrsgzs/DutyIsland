using CommunityToolkit.Mvvm.ComponentModel;
using DutyIsland.Enums;

namespace DutyIsland.Models;

public partial class DutyWindowSettings : ObservableObject
{
    /// <summary>
    /// 是否在设置中启用值日表窗口。
    /// </summary>
    [ObservableProperty] private bool _isEnabled = false;

    /// <summary>
    /// 任务排列方向。
    /// </summary>
    [ObservableProperty] private DutyWindowOrientation _orientation = DutyWindowOrientation.Vertical;

    /// <summary>
    /// 窗口层级，置底语义与 ClassIsland 主窗口一致。
    /// </summary>
    [ObservableProperty] private DutyWindowLayer _layer = DutyWindowLayer.Topmost;

    /// <summary>
    /// 置底时是否让窗口不接收鼠标/触摸，避免干扰桌面操作。
    /// </summary>
    [ObservableProperty] private bool _clickThrough = false;

    /// <summary>
    /// 是否允许拖动窗口。开启点击穿透时实际拖动会被禁用。
    /// </summary>
    [ObservableProperty] private bool _allowDrag = true;

    /// <summary>
    /// 窗口背景透明度。文字保持不透明，只影响背景卡片。
    /// </summary>
    [ObservableProperty] private double _windowOpacity = 0.8;

    /// <summary>
    /// 窗口整体缩放比例。
    /// </summary>
    [ObservableProperty] private double _windowScale = 1.0;

    /// <summary>
    /// 是否显示任务名称。
    /// </summary>
    [ObservableProperty] private bool _showTaskName = true;

    /// <summary>
    /// 是否显示执行者。
    /// </summary>
    [ObservableProperty] private bool _showWorkers = true;

    /// <summary>
    /// 执行者之间的连接符。
    /// </summary>
    [ObservableProperty] private string _connectorString = "、";

    /// <summary>
    /// 隐藏的任务 Guid。空列表表示显示全部任务。
    /// </summary>
    [ObservableProperty] private List<Guid> _hiddenTaskGuids = [];

    /// <summary>
    /// 窗口上次保存的 X 坐标，null 表示使用默认居中位置。
    /// </summary>
    [ObservableProperty] private int? _windowX = null;

    /// <summary>
    /// 窗口上次保存的 Y 坐标，null 表示使用默认居中位置。
    /// </summary>
    [ObservableProperty] private int? _windowY = null;
}
