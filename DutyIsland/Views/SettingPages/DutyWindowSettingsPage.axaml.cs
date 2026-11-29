using System.Collections.ObjectModel;
using Avalonia.Interactivity;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Icons;
using ClassIsland.Shared;
using DutyIsland.Interface.Services;
using DutyIsland.Models;
using DutyIsland.Services;
using DutyIsland.Shared;
using DutyIsland.ViewModels;

namespace DutyIsland.Views.SettingPages;

[Group("duty.settings")]
[SettingsPageInfo("duty.settings.window", "值日表窗口",
    FluentIcons.WindowAppsRegular, FluentIcons.WindowAppsFilled)]
public partial class DutyWindowSettingsPage : SettingsPageBase
{
    private readonly IDutyPlanService _dutyPlanService = IAppHost.GetService<IDutyPlanService>();
    private readonly DutyWindowService _dutyWindowService = IAppHost.GetService<DutyWindowService>();

    private bool _isApplyingBulk;
    private bool _isSubscribed;

    public DutyWindowSettings Settings { get; } = GlobalConstants.Config!.Data.DutyWindow;

    public ObservableCollection<DutyWindowTaskOption> TaskOptions { get; } = [];

    public DutyWindowSettingsPage()
    {
        DataContext = this;
        InitializeComponent();
    }

    private void DutyWindowSettingsPage_OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (_isSubscribed)
        {
            return;
        }

        _isSubscribed = true;
        _dutyPlanService.WhenDutyPlanChanged += DutyPlanServiceOnWhenDutyPlanChanged;
        RebuildTaskOptions();
    }

    private void DutyWindowSettingsPage_OnUnloaded(object? sender, RoutedEventArgs e)
    {
        if (!_isSubscribed)
        {
            return;
        }

        _isSubscribed = false;
        _dutyPlanService.WhenDutyPlanChanged -= DutyPlanServiceOnWhenDutyPlanChanged;

        foreach (var option in TaskOptions)
        {
            option.VisibilityChanged -= OptionOnVisibilityChanged;
        }
    }

    private void DutyPlanServiceOnWhenDutyPlanChanged(object? sender, EventArgs e)
    {
        RebuildTaskOptions();
    }

    private void RebuildTaskOptions()
    {
        foreach (var option in TaskOptions)
        {
            option.VisibilityChanged -= OptionOnVisibilityChanged;
        }

        TaskOptions.Clear();

        var plan = _dutyPlanService.CurrentDutyPlan;
        if (plan == null || plan.Template == null || plan.ComplexItems == null)
        {
            TaskOptionsList.IsVisible = false;
            TaskListEmptyText.IsVisible = true;
            TaskListEmptyText.Text = plan == null
                ? "当前没有启用的值日表。"
                : "当前值日表缺少模板，无法显示任务。";
            return;
        }

        var hidden = (Settings.HiddenTaskGuids ?? []).ToHashSet();
        var connector = Settings.ConnectorString ?? "、";

        foreach (var kvp in plan.ComplexItems.List)
        {
            var workersText = IDutyPlanService.WorkersToString(kvp.Value.First.Workers, connector);
            if (string.IsNullOrWhiteSpace(workersText))
            {
                workersText = "未安排";
            }

            var option = new DutyWindowTaskOption(
                kvp.Key,
                kvp.Value.Second.Name,
                workersText,
                !hidden.Contains(kvp.Key));
            option.VisibilityChanged += OptionOnVisibilityChanged;
            TaskOptions.Add(option);
        }

        TaskOptionsList.IsVisible = TaskOptions.Count > 0;
        TaskListEmptyText.IsVisible = TaskOptions.Count == 0;
        TaskListEmptyText.Text = "当前值日表没有任务。";
    }

    private void OptionOnVisibilityChanged(object? sender, EventArgs e)
    {
        if (_isApplyingBulk || sender is not DutyWindowTaskOption option)
        {
            return;
        }

        var hidden = (Settings.HiddenTaskGuids ?? []).ToHashSet();
        if (option.IsVisible)
        {
            hidden.Remove(option.Guid);
        }
        else
        {
            hidden.Add(option.Guid);
        }

        Settings.HiddenTaskGuids = hidden.ToList();
    }

    private void SelectAllButton_OnClick(object? sender, RoutedEventArgs e)
    {
        _isApplyingBulk = true;
        try
        {
            Settings.HiddenTaskGuids = [];
            foreach (var option in TaskOptions)
            {
                option.IsVisible = true;
            }
        }
        finally
        {
            _isApplyingBulk = false;
        }
    }

    private void SelectNoneButton_OnClick(object? sender, RoutedEventArgs e)
    {
        _isApplyingBulk = true;
        try
        {
            Settings.HiddenTaskGuids = TaskOptions.Select(option => option.Guid).ToList();
            foreach (var option in TaskOptions)
            {
                option.IsVisible = false;
            }
        }
        finally
        {
            _isApplyingBulk = false;
        }
    }

    private void ResetPositionButton_OnClick(object? sender, RoutedEventArgs e)
    {
        _dutyWindowService.ResetPosition();
    }
}
