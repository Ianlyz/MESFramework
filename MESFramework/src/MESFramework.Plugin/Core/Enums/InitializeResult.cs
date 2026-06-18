namespace MESFramework.Core.Enums;

/// <summary>
/// 任务初始化结果
/// </summary>
public enum InitializeResult
{
    /// <summary>初始化成功</summary>
    OK,

    /// <summary>初始化失败，需要重启软件后重新初始化</summary>
    NG
}
