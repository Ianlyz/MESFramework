using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 任务步序接口 - 每个步骤实现此接口
/// </summary>
public interface IStep
{
    /// <summary>步序名称</summary>
    string StepName { get; }

    /// <summary>执行此步序，返回结果决定后续流向</summary>
    Task<StepResult> ExecuteAsync(CancellationToken ct);
}
