using System.ComponentModel;
using System.Reflection;
using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Tasks;

/// <summary>
/// Enum 步序驱动的任务基类
/// 
/// 用法：
///   1. 定义步序枚举（值从 0 开始连续，可用 [Description("中文名")] 标注显示名称）
///   2. 继承此泛型基类
///   3. 重写 ExecuteStepAsync()，用 switch (step) 处理每个步序
///   4. 每个 case 返回 StepResult 控制流向
///
/// StepResult 速查：
///   Ok()        → 继续下一个顺序步序（到最后自动循环回第一步）
///   JumpTo(n)   → 继续，跳转到步序 n
///   Fail()      → 停止，重启从第一步
///   FailTo(n)   → 停止，重启从步序 n
///   用户手动停止 → 暂停在当前步序，再次启动继续
/// </summary>
public abstract class EnumTaskModuleBase<TStepEnum> : ITaskModule
    where TStepEnum : struct, Enum
{
    protected readonly ILogService Logger;

    private readonly List<TStepEnum> _stepOrder;
    private readonly Dictionary<TStepEnum, string> _stepNames;

    private TaskState _state = TaskState.Idle;
    private int _startIndex;
    private bool _isFirstRun = true;

    public string TaskName { get; }
    public TaskState State => _state;
    public IReadOnlyList<IStep> Steps { get; }
    public int CurrentStepIndex { get; private set; }

    public event EventHandler<TaskStateChangedEventArgs>? StateChanged;

    protected EnumTaskModuleBase(string taskName, ILogService logger)
    {
        TaskName = taskName;
        Logger = logger;

        // 自动从枚举发现所有步序
        _stepOrder = Enum.GetValues<TStepEnum>().OrderBy(e => Convert.ToInt32(e)).ToList();
        _stepNames = _stepOrder.ToDictionary(e => e, GetStepName);
        Steps = _stepOrder.Select(e => (IStep)new NamedStep(_stepNames[e])).ToList().AsReadOnly();
    }

    /// <summary>
    /// 执行步序 - 子类用 switch (step) 分发处理
    /// </summary>
    protected abstract Task<StepResult> ExecuteStepAsync(TStepEnum step, CancellationToken ct);

    /// <summary>
    /// 获取步序显示名称 - 默认读 [Description] 特性，无则用枚举名
    /// 子类可重写自定义
    /// </summary>
    protected virtual string GetStepName(TStepEnum step)
    {
        var field = typeof(TStepEnum).GetField(step.ToString());
        var attr = field?.GetCustomAttribute<DescriptionAttribute>();
        return attr?.Description ?? step.ToString()!;
    }

    public async Task ExecuteAsync(CancellationToken ct)
    {
        int currentIndex = _isFirstRun ? 0 : _startIndex;
        _isFirstRun = false;

        SetState(TaskState.Running);
        Logger.Info(category: "Task", message: $"[{TaskName}] 任务启动，从步序 [{_stepNames[_stepOrder[currentIndex]]}] 开始");

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var stepId = _stepOrder[currentIndex];
                CurrentStepIndex = currentIndex;
                RaiseStateChanged();

                Logger.Info(category: "Task", message: $"[{TaskName}] >> 步序 {currentIndex + 1}/{_stepOrder.Count}: {_stepNames[stepId]}");

                StepResult result;
                try
                {
                    result = await ExecuteStepAsync(stepId, ct);
                }
                catch (OperationCanceledException)
                {
                    _startIndex = currentIndex;
                    SetState(TaskState.Paused);
                    Logger.Warn(category: "Task", message: $"[{TaskName}] 任务已暂停（步序 [{_stepNames[stepId]}]）");
                    throw;
                }

                if (result.Continue)
                {
                    if (result.NextStep.HasValue)
                    {
                        int target = result.NextStep.Value;
                        if (target < 0 || target >= _stepOrder.Count)
                        {
                            Logger.Error(category: "Task", message: $"[{TaskName}] 跳转目标 {target} 超出范围 [0..{_stepOrder.Count - 1}]");
                            SetState(TaskState.Error);
                            return;
                        }
                        Logger.Debug(category: "Task", message: $"[{TaskName}] [{_stepNames[stepId]}] → 跳转 [{_stepNames[_stepOrder[target]]}]");
                        currentIndex = target;
                    }
                    else
                    {
                        currentIndex++;
                        if (currentIndex >= _stepOrder.Count)
                        {
                            currentIndex = 0;
                            Logger.Info(category: "Task", message: $"[{TaskName}] 所有步序完成，循环回第一步序");
                        }
                        Logger.Debug(category: "Task", message: $"[{TaskName}] [{_stepNames[stepId]}] → [{_stepNames[_stepOrder[currentIndex]]}]");
                    }
                }
                else
                {
                    _startIndex = result.NextStep ?? 0;
                    var nextName = _stepNames[_stepOrder[_startIndex]];
                    Logger.Info(category: "Task", message: $"[{TaskName}] [{_stepNames[stepId]}] 失败，停止，下次从 [{nextName}] 开始");
                    SetState(TaskState.Idle);
                    return;
                }
            }

            _startIndex = currentIndex;
            SetState(TaskState.Paused);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _startIndex = currentIndex;
            SetState(TaskState.Error);
            Logger.Error($"[{TaskName}] 任务异常: {ex.Message}", ex, "Task");
            throw;
        }
    }

    public void Reset()
    {
        CurrentStepIndex = 0;
        _startIndex = 0;
        _isFirstRun = true;
        SetState(TaskState.Idle);
    }

    private void SetState(TaskState newState)
    {
        var old = _state;
        _state = newState;
        var name = CurrentStepIndex >= 0 && CurrentStepIndex < _stepOrder.Count
            ? _stepNames[_stepOrder[CurrentStepIndex]] : "";
        StateChanged?.Invoke(this, new TaskStateChangedEventArgs
        {
            OldState = old, NewState = newState,
            CurrentStepIndex = CurrentStepIndex, CurrentStepName = name
        });
    }

    private void RaiseStateChanged()
    {
        var name = _stepNames[_stepOrder[CurrentStepIndex]];
        StateChanged?.Invoke(this, new TaskStateChangedEventArgs
        {
            OldState = _state, NewState = _state,
            CurrentStepIndex = CurrentStepIndex, CurrentStepName = name
        });
    }
}

internal class NamedStep : IStep
{
    public string StepName { get; }
    public NamedStep(string name) => StepName = name;
    public Task<StepResult> ExecuteAsync(CancellationToken ct) => Task.FromResult(StepResult.Ok());
}
