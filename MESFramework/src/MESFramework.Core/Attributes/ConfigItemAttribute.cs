using MESFramework.Core.Enums;

namespace MESFramework.Core.Attributes;

/// <summary>
/// 配置项控件类型
/// </summary>
public enum ConfigControlType
{
    /// <summary>根据属性类型自动选择（默认）</summary>
    Auto = 0,
    /// <summary>下拉列表（需要外部提供选项）</summary>
    ComboBox = 1,
    /// <summary>导航排序（弹窗上下调节）</summary>
    NavigationOrder = 2
}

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

    /// <summary>控件类型，Auto 根据属性类型自动选择</summary>
    public ConfigControlType ControlType { get; set; } = ConfigControlType.Auto;
}
