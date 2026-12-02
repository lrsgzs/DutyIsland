using System.Runtime.CompilerServices;
using Avalonia.Threading;
using ClassIsland.Core.Abstractions.Automation;
using ClassIsland.Core.Attributes;
using ClassIsland.Core.Icons;
using ClassIsland.Shared.Models.Automation;
using DutyIsland.Services;

namespace DutyIsland.Services.Automations.Actions;

/// <summary>
/// 切换值日表窗口的显示状态，并在行动恢复时还原触发前的状态。
/// </summary>
[ActionInfo("duty.actions.toggleWindow", "开关值日表窗口", FluentIcons.WindowAppsRegular)]
public class ToggleDutyWindowAction : ActionBase
{
    private static readonly ConditionalWeakTable<ActionItem, StrongBox<bool>> PreviousStates = new();

    private DutyWindowService DutyWindowService { get; }

    public ToggleDutyWindowAction(DutyWindowService dutyWindowService)
    {
        DutyWindowService = dutyWindowService;
    }

    protected override async Task OnInvoke()
    {
        await base.OnInvoke();

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (IsRevertable)
            {
                // 同一行动项重复触发时保留第一次触发前的状态，恢复才能回到真正的初始状态。
                PreviousStates.GetValue(ActionItem, _ => new StrongBox<bool>(DutyWindowService.IsEnabled));
            }

            DutyWindowService.ToggleEnabled();
        });
    }

    protected override async Task OnRevert()
    {
        await base.OnRevert();

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (PreviousStates.TryGetValue(ActionItem, out var state))
            {
                DutyWindowService.SetEnabled(state.Value);
                PreviousStates.Remove(ActionItem);
            }
        });
    }
}
