using MESFramework.Core.Enums;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 任务模块接口 - 自定义任务只需实现此接口，即可被任务管理器自动识别和调度
/// </summary>
public interface ITaskModule : IDisposable
{
    /// <summary>任务名称</summary>
    string TaskName { get; }

    /// <summary>当前运行状态</summary>
    TaskState State { get; }

    /// <summary>步序列表</summary>
    IReadOnlyList<IStep> Steps { get; }

    /// <summary>当前执行到的步序索引</summary>
    int CurrentStepIndex { get; }

    /// <summary>
    /// 初始化任务资源。软件启动并注册任务后会自动调用一次。
    /// 自定义任务可在此加载配方、建立缓存、读取设备参数等启动前准备内容。
    /// </summary>
    /// <param name="ct">取消令牌</param>
    Task<InitializeResult> InitializeAsync(CancellationToken ct);

    /// <summary>
    /// 执行任务，从当前步序节点开始
    /// 停止后再次调用可从停止节点继续
    /// </summary>
    /// <param name="ct">取消令牌</param>
    Task ExecuteAsync(CancellationToken ct);

    /// <summary>重置任务到初始状态</summary>
    void Reset();

    /// <summary>标记任务已失效并释放资源</summary>
    void MarkInvalid();

    /// <summary>状态变化事件</summary>
    event EventHandler<TaskStateChangedEventArgs>? StateChanged;
}

/// <summary>任务状态变化事件参数</summary>
public class TaskStateChangedEventArgs : EventArgs
{
    public TaskState OldState { get; set; }
    public TaskState NewState { get; set; }
    public int CurrentStepIndex { get; set; }
    public string CurrentStepName { get; set; } = "";
}
