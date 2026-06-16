namespace MESFramework.Core.Enums;

/// <summary>
/// 任务运行状态
/// </summary>
public enum TaskState
{
    /// <summary>空闲</summary>
    Idle = 0,
    /// <summary>运行中</summary>
    Running = 1,
    /// <summary>已暂停</summary>
    Paused = 2,
    /// <summary>已完成</summary>
    Completed = 3,
    /// <summary>出错</summary>
    Error = 4
}
