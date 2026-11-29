using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using DutyIsland.Interface.Services;
using DutyIsland.Models;

namespace DutyIsland.ViewModels;

/// <summary>
/// 值日表窗口中的一条任务。
/// </summary>
public sealed record DutyWindowTaskItem(
    Guid Guid,
    string Name,
    string WorkersText,
    bool ShowName,
    bool ShowWorkers,
    bool HasWorkers);

/// <summary>
/// 值日表窗口显示模型。
/// </summary>
public partial class DutyWindowViewModel : ObservableObject, IDisposable
{
    private readonly IDutyPlanService _dutyPlanService;

    public DutyWindowSettings Settings { get; }

    public ObservableCollection<DutyWindowTaskItem> Tasks { get; } = [];

    [ObservableProperty] private string _planName = "今日值日";
    [ObservableProperty] private string _dateText = string.Empty;
    [ObservableProperty] private string _emptyText = "当前没有启用的值日表";
    [ObservableProperty] private bool _isEmpty = true;
    [ObservableProperty] private bool _hasTasks;

    public DutyWindowViewModel(IDutyPlanService dutyPlanService, DutyWindowSettings settings)
    {
        _dutyPlanService = dutyPlanService;
        Settings = settings;
        Settings.PropertyChanged += SettingsOnPropertyChanged;
        Refresh();
    }

    private void SettingsOnPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(Settings.HiddenTaskGuids)
            or nameof(Settings.ShowTaskName)
            or nameof(Settings.ShowWorkers)
            or nameof(Settings.ConnectorString))
        {
            Refresh();
        }
    }

    public void Refresh()
    {
        var plan = _dutyPlanService.CurrentDutyPlan;
        PlanName = string.IsNullOrWhiteSpace(plan?.Name) ? "今日值日" : plan.Name;
        DateText = DateTime.Now.ToString("M月d日 dddd");

        var taskItems = new List<DutyWindowTaskItem>();
        var emptyText = string.Empty;

        if (plan == null)
        {
            emptyText = "当前没有启用的值日表";
        }
        else if (plan.Template == null)
        {
            emptyText = "值日表模板缺失";
        }
        else
        {
            var complexItems = plan.ComplexItems;
            if (complexItems == null)
            {
                emptyText = "值日表模板缺失";
            }
            else
            {
                var hidden = (Settings.HiddenTaskGuids ?? []).ToHashSet();
                var connector = Settings.ConnectorString ?? "、";
                var totalTaskCount = complexItems.List.Count;

                foreach (var kvp in complexItems.List)
                {
                    if (hidden.Contains(kvp.Key))
                    {
                        continue;
                    }

                    var workers = kvp.Value.First.Workers;
                    var workersText = IDutyPlanService.WorkersToString(workers, connector);
                    if (string.IsNullOrWhiteSpace(workersText))
                    {
                        workersText = "未安排";
                    }

                    taskItems.Add(new DutyWindowTaskItem(
                        kvp.Key,
                        kvp.Value.Second.Name,
                        workersText,
                        Settings.ShowTaskName,
                        Settings.ShowWorkers,
                        workers.Count > 0));
                }

                if (taskItems.Count == 0)
                {
                    emptyText = totalTaskCount == 0
                        ? "当前值日表没有任务"
                        : "未选择要显示的任务";
                }
            }
        }

        if (!Tasks.SequenceEqual(taskItems))
        {
            Tasks.Clear();
            foreach (var item in taskItems)
            {
                Tasks.Add(item);
            }
        }

        EmptyText = emptyText;
        HasTasks = taskItems.Count > 0;
        IsEmpty = !HasTasks;
    }

    public void Dispose()
    {
        Settings.PropertyChanged -= SettingsOnPropertyChanged;
    }
}
