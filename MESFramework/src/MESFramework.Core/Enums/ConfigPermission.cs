namespace MESFramework.Core.Enums;

/// <summary>
/// 配置项最低可编辑权限
/// </summary>
public enum ConfigPermission
{
    /// <summary>所有角色均可查看，不可编辑</summary>
    ReadOnly = 0,
    /// <summary>Engineer及以上可编辑</summary>
    Engineer = 1,
    /// <summary>仅Developer可编辑</summary>
    Developer = 2
}
