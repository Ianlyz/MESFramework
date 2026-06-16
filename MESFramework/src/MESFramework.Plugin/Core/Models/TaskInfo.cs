using MESFramework.Core.Enums;

namespace MESFramework.Core.Models;

/// <summary>
/// 任务运行时信息，用于UI展示
/// </summary>
public class TaskInfo
{
    public string TaskName { get; set; } = "";
    public TaskState State { get; set; } = TaskState.Idle;
    public int CurrentStepIndex { get; set; }
    public string CurrentStepName { get; set; } = "";
    public int TotalSteps { get; set; }
    public DateTime? StartTime { get; set; }
    public string ErrorMessage { get; set; } = "";
}
