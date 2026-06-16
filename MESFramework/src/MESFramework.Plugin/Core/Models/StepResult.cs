namespace MESFramework.Core.Models;

/// <summary>
/// 步序执行结果 - 控制任务流向
/// </summary>
public class StepResult
{
    /// <summary>是否继续执行：true=继续，false=停止任务</summary>
    public bool Continue { get; }

    /// <summary>
    /// 下一个步序索引（对应 Enum 的 int 值）
    /// null = 按顺序走下一个步序（false 时默认回到第一步）
    /// 有值 = 跳转/从指定步序开始
    /// </summary>
    public int? NextStep { get; }

    private StepResult(bool continueExecution, int? nextStep)
    {
        Continue = continueExecution;
        NextStep = nextStep;
    }

    /// <summary>继续执行下一个顺序步序</summary>
    public static StepResult Ok() => new(true, null);

    /// <summary>继续执行，跳转到指定步序</summary>
    public static StepResult JumpTo(int stepIndex) => new(true, stepIndex);

    /// <summary>停止任务，再次启动时从第一步开始</summary>
    public static StepResult Fail() => new(false, null);

    /// <summary>停止任务，再次启动时从指定步序开始</summary>
    public static StepResult FailTo(int stepIndex) => new(false, stepIndex);
}
