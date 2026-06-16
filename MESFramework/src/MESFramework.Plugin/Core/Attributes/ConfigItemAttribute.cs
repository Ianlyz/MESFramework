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
    public string DisplayName { get; set; } = "";
    public string Group { get; set; } = "\u901a\u7528";
    public string Description { get; set; } = "";
    public ConfigPermission Permission { get; set; } = ConfigPermission.ReadOnly;
    public int Order { get; set; }
    public bool IsSystemParameter { get; set; }

    /// <summary>控件类型，Auto 根据属性类型自动选择</summary>
    public ConfigControlType ControlType { get; set; } = ConfigControlType.Auto;
}
