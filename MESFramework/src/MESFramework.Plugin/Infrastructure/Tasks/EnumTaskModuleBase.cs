using System.ComponentModel;
using System.Reflection;
using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Tasks;

/// <summary>
/// Enum 步序驱动的任务基类。
///
/// StepResult 语义：
/// Next()        继续执行下一个顺序步序；若当前是最后一步，则回到第一个步序继续执行。
/// Goto(n)       跳转到指定步序。
/// Error()       结束当前任务步序，下次启动从第一个步序重新执行。
/// ErrorGoto(n)  结束当前任务步序，下次启动从指定步序执行。
/// End()         自主结束当前任务所有步序，任务标记为已完成且不能再次启动，只能重启软件。
/// Fatal()       致命错误，所有任务停止且不能再次启动，只能重启软件。
/// 用户手动停止   暂停在当前步序，再次启动继续。
/// </summary>
public abstract class EnumTaskModuleBase<TStepEnum> : ITaskModule
    where TStepEnum : struct, Enum
{
    protected readonly ILogService Logger;

    private readonly List<TStepEnum> _stepOrder;
    private readonly Dictionary<TStepEnum, string> _stepNames;

    private TaskState _state = TaskState.Initializing;
    private int _startIndex;
    private bool _isFirstRun = true;
    private bool _disposed;

    public string TaskName { get; }
    public TaskState State => _state;
    public IReadOnlyList<IStep> Steps { get; }
    public int CurrentStepIndex { get; private set; }

    public event EventHandler<TaskStateChangedEventArgs>? StateChanged;

    protected EnumTaskModuleBase(string taskName, ILogService logger)
    {
        TaskName = taskName;
        Logger = logger;

        _stepOrder = Enum.GetValues<TStepEnum>().OrderBy(e => Convert.ToInt32(e)).ToList();
        _stepNames = _stepOrder.ToDictionary(e => e, GetStepName);
        Steps = _stepOrder.Select(e => (IStep)new NamedStep(_stepNames[e])).ToList().AsReadOnly();
    }

    protected abstract Task<StepResult> ExecuteStepAsync(TStepEnum step, CancellationToken ct);

    /// <summary>
    /// 软件启动后自动调用的任务初始化入口。子类可重写加载设备、配方、缓存等内容。
    /// </summary>
    protected abstract Task<InitializeResult> OnInitializeAsync(CancellationToken ct);

    public async Task<InitializeResult> InitializeAsync(CancellationToken ct)
    {
        SetState(TaskState.Initializing);
        Logger.TaskInfo($"[{TaskName}] 初始化开始");
        try
        {
            var result = await OnInitializeAsync(ct).ConfigureAwait(false);
            if (result == InitializeResult.NG)
            {
                SetState(TaskState.InitializationFailed);
                Logger.TaskError($"[{TaskName}] 初始化失败，返回 NG，需要重启软件后重新初始化");
                return InitializeResult.NG;
            }

            SetState(TaskState.Idle);
            Logger.TaskInfo($"[{TaskName}] 初始化完成");
            return InitializeResult.OK;
        }
        catch (Exception ex)
        {
            SetState(TaskState.InitializationFailed);
            Logger.TaskError($"[{TaskName}] 初始化失败: {ex.Message}", ex);
            throw;
        }
    }

    protected virtual string GetStepName(TStepEnum step)
    {
        var field = typeof(TStepEnum).GetField(step.ToString());
        var attr = field?.GetCustomAttribute<DescriptionAttribute>();
        return attr?.Description ?? step.ToString()!;
    }

    public async Task ExecuteAsync(CancellationToken ct)
    {
        if (_state == TaskState.Completed || _state == TaskState.Fatal || _state == TaskState.Invalid)
        {
            Logger.TaskWarn($"[{TaskName}] 已完成，不能再次启动当前任务");
            return;
        }

        int currentIndex = _isFirstRun ? 0 : _startIndex;
        _isFirstRun = false;

        SetState(TaskState.Running);
        Logger.TaskInfo($"[{TaskName}] 任务启动，从步序 [{_stepNames[_stepOrder[currentIndex]]}] 开始");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var stepId = _stepOrder[currentIndex];
                CurrentStepIndex = currentIndex;
                RaiseStateChanged();

                Logger.TaskInfo($"[{TaskName}] >> 步序 {currentIndex + 1}/{_stepOrder.Count}: {_stepNames[stepId]}");

                StepResult result;
                try
                {
                    result = await ExecuteStepAsync(stepId, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    if (_state == TaskState.Fatal || _state == TaskState.Invalid)
                    {
                        throw;
                    }

                    _startIndex = currentIndex;
                    SetState(TaskState.Paused);
                    Logger.TaskWarn($"[{TaskName}] 任务已暂停（步序 [{_stepNames[stepId]}]）");
                    throw;
                }

                switch (result.Kind)
                {
                    case StepResultKind.Next:
                        currentIndex++;
                        if (currentIndex >= _stepOrder.Count)
                        {
                            currentIndex = 0;
                        }

                        Logger.TaskDebug($"[{TaskName}] [{_stepNames[stepId]}] Next -> [{_stepNames[_stepOrder[currentIndex]]}]");
                        break;

                    case StepResultKind.Goto:
                        currentIndex = ValidateTargetStep(result.TargetStep);
                        Logger.TaskDebug($"[{TaskName}] [{_stepNames[stepId]}] Goto -> [{_stepNames[_stepOrder[currentIndex]]}]");
                        break;

                    case StepResultKind.Error:
                        var errorStepName = _stepNames[stepId];
                        _startIndex = 0;
                        CurrentStepIndex = _startIndex;
                        Logger.TaskError($"[{TaskName}] [{errorStepName}] Error，当前任务步序结束，下次启动从第一步开始。{result.Message}");
                        SetState(TaskState.Error);
                        throw new TaskErrorException(TaskName, result.Message);

                    case StepResultKind.ErrorGoto:
                        errorStepName = _stepNames[stepId];
                        _startIndex = ValidateTargetStep(result.TargetStep);
                        var nextName = _stepNames[_stepOrder[_startIndex]];
                        CurrentStepIndex = _startIndex;
                        Logger.TaskError($"[{TaskName}] [{errorStepName}] ErrorGoto，当前任务步序结束，下次启动从 [{nextName}] 开始。{result.Message}");
                        SetState(TaskState.Error);
                        throw new TaskErrorException(TaskName, result.Message);

                    case StepResultKind.End:
                        Logger.TaskInfo($"[{TaskName}] [{_stepNames[stepId]}] End，任务已完成，不能再次启动，只能重启软件。{result.Message}");
                        SetState(TaskState.Completed);
                        return;

                    case StepResultKind.Fatal:
                        SetState(TaskState.Fatal);
                        Logger.TaskFatal($"[{TaskName}] 致命错误: {result.Message}");
                        throw new TaskFatalException(TaskName, result.Message);
                }
            }

            _startIndex = currentIndex;
            SetState(TaskState.Paused);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (TaskFatalException)
        {
            throw;
        }
        catch (TaskErrorException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _startIndex = currentIndex;
            SetState(TaskState.Fatal);
            var currentStepName = CurrentStepIndex >= 0 && CurrentStepIndex < _stepOrder.Count
                ? _stepNames[_stepOrder[CurrentStepIndex]]
                : "";
            var fatalMessage =
                $"[{TaskName}] 未知异常，执行 Fatal 逻辑。当前步序: {CurrentStepIndex + 1}/{_stepOrder.Count} {currentStepName}；异常类型: {ex.GetType().FullName}；异常信息: {ex.Message}";
            Logger.TaskFatal(fatalMessage, ex);
            throw new TaskFatalException(TaskName, fatalMessage, ex);
        }
    }

    public void Reset()
    {
        if (_state == TaskState.Completed || _state == TaskState.Fatal || _state == TaskState.Invalid)
            return;

        CurrentStepIndex = 0;
        _startIndex = 0;
        _isFirstRun = true;
        SetState(TaskState.Idle);
    }

    public void MarkInvalid()
    {
        if (_state == TaskState.Fatal)
            return;

        SetState(TaskState.Invalid);
        Dispose();
    }

    public virtual void Dispose()
    {
        _disposed = true;
    }

    private int ValidateTargetStep(int? targetStep)
    {
        if (!targetStep.HasValue)
            throw new InvalidOperationException("目标步序不能为空");

        int target = targetStep.Value;
        if (target < 0 || target >= _stepOrder.Count)
            throw new InvalidOperationException($"跳转目标 {target} 超出范围 [0..{_stepOrder.Count - 1}]");

        return target;
    }

    private void SetState(TaskState newState)
    {
        if (_disposed && newState != TaskState.Invalid && newState != TaskState.Fatal)
            return;

        var old = _state;
        _state = newState;
        var name = CurrentStepIndex >= 0 && CurrentStepIndex < _stepOrder.Count
            ? _stepNames[_stepOrder[CurrentStepIndex]] : "";
        StateChanged?.Invoke(this, new TaskStateChangedEventArgs
        {
            OldState = old,
            NewState = newState,
            CurrentStepIndex = CurrentStepIndex,
            CurrentStepName = name
        });
    }

    private void RaiseStateChanged()
    {
        var name = _stepNames[_stepOrder[CurrentStepIndex]];
        StateChanged?.Invoke(this, new TaskStateChangedEventArgs
        {
            OldState = _state,
            NewState = _state,
            CurrentStepIndex = CurrentStepIndex,
            CurrentStepName = name
        });
    }
}

internal class NamedStep : IStep
{
    public string StepName { get; }
    public NamedStep(string name) => StepName = name;
    public Task<StepResult> ExecuteAsync(CancellationToken ct) => Task.FromResult(StepResult.Next());
}

