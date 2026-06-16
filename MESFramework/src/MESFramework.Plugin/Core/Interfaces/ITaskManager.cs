using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 任务管理器接口 - 管理所有自定义任务的启动、停止
/// </summary>
public interface ITaskManager
{
    /// <summary>所有已注册的任务模块</summary>
    IReadOnlyList<ITaskModule> Tasks { get; }

    /// <summary>注册任务模块</summary>
    void RegisterTask(ITaskModule task);

    /// <summary>启动所有任务</summary>
    Task StartAllAsync();

    /// <summary>停止所有任务</summary>
    Task StopAllAsync();

    /// <summary>是否正在运行</summary>
    bool IsRunning { get; }

    /// <summary>获取所有任务的状态信息</summary>
    IList<TaskInfo> GetAllTaskInfo();

    /// <summary>任务状态变化事件（供UI绑定）</summary>
    event EventHandler? TaskStateChanged;
}
