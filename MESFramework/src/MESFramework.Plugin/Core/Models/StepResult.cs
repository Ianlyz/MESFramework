namespace MESFramework.Core.Models;

/// <summary>
/// 步序执行结果 - 控制任务流向。
/// </summary>
public class StepResult
{
    public StepResultKind Kind { get; }

    /// <summary>目标步序索引（对应 Enum 的 int 值）。仅 Goto / ErrorGoto 使用。</summary>
    public int? TargetStep { get; }

    public string Message { get; }

    private StepResult(StepResultKind kind, int? targetStep = null, string message = "")
    {
        Kind = kind;
        TargetStep = targetStep;
        Message = message;
    }

    /// <summary>继续执行下一个顺序步序。若当前是最后一个步序，则回到第一个步序继续执行。</summary>
    public static StepResult Next() => new(StepResultKind.Next);

    /// <summary>跳转到指定步序。</summary>
    public static StepResult Goto(int stepIndex) => new(StepResultKind.Goto, stepIndex);

    /// <summary>结束当前任务步序，下次启动从第一个步序重新执行。</summary>
    public static StepResult Error(string message = "") => new(StepResultKind.Error, message: message);

    /// <summary>结束当前任务步序，下次启动从指定步序执行。</summary>
    public static StepResult ErrorGoto(int stepIndex, string message = "") => new(StepResultKind.ErrorGoto, stepIndex, message);

    /// <summary>自主结束当前任务所有步序，任务标记为已完成且不能再次启动，只能重启软件。</summary>
    public static StepResult End(string message = "") => new(StepResultKind.End, message: message);

    /// <summary>致命错误，所有任务停止且不能再次启动，只能重启软件重新初始化。</summary>
    public static StepResult Fatal(string message = "") => new(StepResultKind.Fatal, message: message);
}

public enum StepResultKind
{
    Next,
    Goto,
    Error,
    ErrorGoto,
    End,
    Fatal
}
