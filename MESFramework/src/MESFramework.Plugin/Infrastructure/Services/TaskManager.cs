using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Services;

/// <summary>
/// 任务管理器实现 - 管理所有任务的生命周期
/// </summary>
public class TaskManager : ITaskManager
{
    private readonly ILogService _logService;
    private readonly List<ITaskModule> _tasks = new();
    private readonly List<CancellationTokenSource> _cancellationTokenSources = new();
    private readonly Dictionary<ITaskModule, CancellationTokenSource> _runningTaskTokenSources = new();
    private readonly List<Task> _runningTasks = new();
    private readonly SemaphoreSlim _initializationLock = new(1, 1);
    private Task? _initializationTask;

    public IReadOnlyList<ITaskModule> Tasks => _tasks.AsReadOnly();
    public bool IsRunning { get; private set; }
    public bool IsInitializing { get; private set; }
    public bool IsInitialized { get; private set; }
    public bool IsInitializationFailed { get; private set; }
    public bool IsFatalError { get; private set; }
    public bool IsCompleted => _tasks.Count > 0 && _tasks.All(t => t.State == TaskState.Completed);
    public bool IsError => _tasks.Any(t => t.State == TaskState.Error);
    public string InitializationErrorMessage { get; private set; } = "";
    public string FatalErrorMessage { get; private set; } = "";
    public bool CanStart => IsInitialized
                            && !IsInitializationFailed
                            && !IsFatalError
                            && !IsInitializing
                            && !IsRunning
                            && _tasks.Any(t => t.State != TaskState.Completed
                                               && t.State != TaskState.Fatal
                                               && t.State != TaskState.Invalid);
    public event EventHandler? TaskStateChanged;

    public TaskManager(ILogService logService)
    {
        _logService = logService;
    }

    public void RegisterTask(ITaskModule task)
    {
        if (!_tasks.Contains(task))
        {
            _tasks.Add(task);
            task.StateChanged += (s, e) => TaskStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public async Task InitializeAllAsync(CancellationToken ct = default)
    {
        await _initializationLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            _initializationTask ??= InitializeAllCoreAsync(ct);
        }
        finally
        {
            _initializationLock.Release();
        }

        await _initializationTask.ConfigureAwait(false);
    }

    private async Task InitializeAllCoreAsync(CancellationToken ct)
    {
        IsInitializing = true;
        IsInitialized = false;
        IsInitializationFailed = false;
        InitializationErrorMessage = "";
        TaskStateChanged?.Invoke(this, EventArgs.Empty);

        try
        {
            var initializationTasks = _tasks
                .Select(task => InitializeTaskAsync(task, ct))
                .ToArray();

            await Task.WhenAll(initializationTasks).ConfigureAwait(false);

            IsInitialized = true;
        }
        catch (Exception ex)
        {
            IsInitializationFailed = true;
            InitializationErrorMessage = ex.Message;
            throw;
        }
        finally
        {
            IsInitializing = false;
            TaskStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static async Task InitializeTaskAsync(ITaskModule task, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var result = await task.InitializeAsync(ct).ConfigureAwait(false);
        if (result == InitializeResult.NG)
        {
            throw new InvalidOperationException($"任务 [{task.TaskName}] 初始化返回 NG，需要重启软件后重新初始化");
        }
    }

    public Task StartAllAsync()
    {
        if (IsRunning) return Task.CompletedTask;
        if (!CanStart)
        {
            TaskStateChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        IsRunning = true;
        _cancellationTokenSources.Clear();
        _runningTaskTokenSources.Clear();
        _runningTasks.Clear();

        foreach (var task in _tasks.Where(t => t.State != TaskState.Completed
                                               && t.State != TaskState.Fatal
                                               && t.State != TaskState.Invalid))
        {
            var cts = new CancellationTokenSource();
            _cancellationTokenSources.Add(cts);
            _runningTaskTokenSources[task] = cts;

            var runTask = Task.Run(async () =>
            {
                try
                {
                    await task.ExecuteAsync(cts.Token);
                }
                catch (OperationCanceledException)
                {
                    // 用户停止，正常忽略
                }
                catch (TaskErrorException ex)
                {
                    HandleTaskError(ex);
                }
                catch (TaskFatalException ex)
                {
                    HandleFatal(ex);
                }
                catch (Exception ex)
                {
                    var fatalMessage =
                        $"[{task.TaskName}] 未处理异常，执行 Fatal 逻辑。异常类型: {ex.GetType().FullName}；异常信息: {ex.Message}";
                    _logService.TaskFatal(fatalMessage, ex);
                    HandleFatal(new TaskFatalException(task.TaskName, fatalMessage, ex));
                }
            });

            _runningTasks.Add(runTask);
        }

        if (_runningTasks.Count == 0)
        {
            IsRunning = false;
            TaskStateChanged?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        _ = WatchRunningTasksAsync(_runningTasks.ToArray());
        TaskStateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    private async Task WatchRunningTasksAsync(Task[] runningTasks)
    {
        try
        {
            await Task.WhenAll(runningTasks).ConfigureAwait(false);
        }
        catch
        {
            // 单个任务内部已记录异常，这里只负责刷新整体运行态
        }

        IsRunning = false;
        TaskStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void HandleTaskError(TaskErrorException ex)
    {
        IsRunning = false;

        foreach (var (task, cts) in _runningTaskTokenSources)
        {
            if (task.TaskName == ex.TaskName || task.State != TaskState.Running)
                continue;

            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
            }
        }

        TaskStateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void HandleFatal(TaskFatalException ex)
    {
        IsFatalError = true;
        FatalErrorMessage = ex.Message;
        IsRunning = false;

        foreach (var cts in _cancellationTokenSources)
        {
            if (!cts.IsCancellationRequested)
                cts.Cancel();
        }

        foreach (var task in _tasks)
        {
            if (task.TaskName == ex.TaskName)
            {
                task.Dispose();
            }
            else
            {
                task.MarkInvalid();
            }
        }

        foreach (var cts in _cancellationTokenSources)
        {
            cts.Dispose();
        }

        _cancellationTokenSources.Clear();
        _runningTaskTokenSources.Clear();
        TaskStateChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task StopAllAsync()
    {
        if (!IsRunning) return Task.CompletedTask;

        foreach (var cts in _cancellationTokenSources)
        {
            if (!cts.IsCancellationRequested)
            {
                cts.Cancel();
            }
        }

        IsRunning = false;
        TaskStateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public IList<TaskInfo> GetAllTaskInfo()
    {
        return _tasks.Select(t => new TaskInfo
        {
            TaskName = t.TaskName,
            State = t.State,
            CurrentStepIndex = t.CurrentStepIndex,
            CurrentStepName = t.CurrentStepIndex >= 0 && t.CurrentStepIndex < t.Steps.Count
                ? t.Steps[t.CurrentStepIndex].StepName : "",
            TotalSteps = t.Steps.Count
        }).ToList();
    }
}

