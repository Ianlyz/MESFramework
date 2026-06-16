using MESFramework.Core.Enums;

namespace MESFramework.Core.Attributes;

/// <summary>
/// 标注配置属性，用于自动生成配置界面UI
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false)]
public class ConfigItemAttribute : Attribute
{
    /// <summary>显示名称</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>分组名称</summary>
    public string Group { get; set; } = "通用";

    /// <summary>描述/提示信息</summary>
    public string Description { get; set; } = "";

    /// <summary>最低可编辑权限</summary>
    public ConfigPermission Permission { get; set; } = ConfigPermission.ReadOnly;

    /// <summary>显示顺序，数值越小越靠前</summary>
    public int Order { get; set; }

    /// <summary>是否为系统参数（系统参数仅Developer可编辑）</summary>
    public bool IsSystemParameter { get; set; }
}
