namespace MESFramework.Core.Models;

/// <summary>
/// 左侧导航栏项目
/// </summary>
public class NavItem
{
    /// <summary>显示名称</summary>
    public string DisplayName { get; set; } = "";

    /// <summary>关联的 Prism 视图名称（RegisterForNavigation 时的名称）</summary>
    public string ViewName { get; set; } = "";

    /// <summary>图标文本（可选，支持 Emoji 或 Segoe MDL2 Assets 字符）</summary>
    public string Icon { get; set; } = "";

    public override string ToString() => DisplayName;
}
