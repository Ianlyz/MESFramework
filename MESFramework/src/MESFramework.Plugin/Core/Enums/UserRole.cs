namespace MESFramework.Core.Enums;

/// <summary>
/// 用户角色枚举，决定操作权限级别
/// </summary>
public enum UserRole
{
    /// <summary>操作员 - 仅查看</summary>
    Operator = 0,
    /// <summary>工程师 - 可编辑非系统参数</summary>
    Engineer = 1,
    /// <summary>开发者 - 可编辑所有参数</summary>
    Developer = 2
}
