using CommunityToolkit.Mvvm.ComponentModel;

namespace DutyIsland.ViewModels;

/// <summary>
/// 设置页中的一条任务显示选项。
/// </summary>
public partial class DutyWindowTaskOption : ObservableObject
{
    private bool _isVisible;

    public Guid Guid { get; }
    public string Name { get; }
    public string WorkersPreview { get; }

    public bool IsVisible
    {
        get => _isVisible;
        set
        {
            if (SetProperty(ref _isVisible, value))
            {
                VisibilityChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public event EventHandler? VisibilityChanged;

    public DutyWindowTaskOption(Guid guid, string name, string workersPreview, bool isVisible)
    {
        Guid = guid;
        Name = name;
        WorkersPreview = workersPreview;
        _isVisible = isVisible;
    }
}
