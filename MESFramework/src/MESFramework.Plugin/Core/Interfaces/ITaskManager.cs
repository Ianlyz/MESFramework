using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 任务管理器接口 - 管理所有自定义任务的启动、停止
/// </summary>
public interface ITaskManager
{
    /// <summary>所有已注册的任务模块</summary>
    IReadOnlyList<ITaskModule> Tasks { get; }

    /// <summary>是否正在初始化任务</summary>
    bool IsInitializing { get; }

    /// <summary>任务初始化是否已成功完成</summary>
    bool IsInitialized { get; }

    /// <summary>任务初始化是否失败</summary>
    bool IsInitializationFailed { get; }

    /// <summary>任务是否发生致命错误</summary>
    bool IsFatalError { get; }

    /// <summary>是否所有任务都已完成</summary>
    bool IsCompleted { get; }

    /// <summary>是否存在普通错误任务</summary>
    bool IsError { get; }

    /// <summary>初始化失败信息</summary>
    string InitializationErrorMessage { get; }

    /// <summary>致命错误信息</summary>
    string FatalErrorMessage { get; }

    /// <summary>当前是否允许启动任务</summary>
    bool CanStart { get; }

    /// <summary>注册任务模块</summary>
    void RegisterTask(ITaskModule task);

    /// <summary>初始化所有任务模块</summary>
    Task InitializeAllAsync(CancellationToken ct = default);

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
