using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Services;

/// <summary>
/// 任务管理器实现 - 管理所有任务的生命周期
/// </summary>
public class TaskManager : ITaskManager
{
    private readonly List<ITaskModule> _tasks = new();
    private readonly List<CancellationTokenSource> _cancellationTokenSources = new();
    private readonly List<Task> _runningTasks = new();

    public IReadOnlyList<ITaskModule> Tasks => _tasks.AsReadOnly();
    public bool IsRunning { get; private set; }
    public event EventHandler? TaskStateChanged;

    public void RegisterTask(ITaskModule task)
    {
        if (!_tasks.Contains(task))
        {
            _tasks.Add(task);
            task.StateChanged += (s, e) => TaskStateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public Task StartAllAsync()
    {
        if (IsRunning) return Task.CompletedTask;

        IsRunning = true;
        _cancellationTokenSources.Clear();
        _runningTasks.Clear();

        foreach (var task in _tasks)
        {
            // 仅重置异常任务；Idle(步序返回失败停止) 和 Paused(用户手动停止) 保留各自的起始位置
            if (task.State == TaskState.Error)
            {
                task.Reset();
            }

            var cts = new CancellationTokenSource();
            _cancellationTokenSources.Add(cts);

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
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Task {task.TaskName} error: {ex.Message}");
                }
            });

            _runningTasks.Add(runTask);
        }

        TaskStateChanged?.Invoke(this, EventArgs.Empty);
        return Task.CompletedTask;
    }

    public async Task StopAllAsync()
    {
        if (!IsRunning) return;

        foreach (var cts in _cancellationTokenSources)
        {
            cts.Cancel();
        }

        try
        {
            await Task.WhenAll(_runningTasks);
        }
        catch
        {
            // 忽略取消异常
        }

        IsRunning = false;
        TaskStateChanged?.Invoke(this, EventArgs.Empty);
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
