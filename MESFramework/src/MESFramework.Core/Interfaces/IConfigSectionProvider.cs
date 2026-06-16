namespace MESFramework.Core.Interfaces;

/// <summary>
/// 配置分区提供者——Host 项目实现此接口以注册自定义配置项
/// </summary>
public interface IConfigSectionProvider
{
    /// <summary>分区名称（对应 Tab 页）</summary>
    string SectionName { get; }

    /// <summary>是否允许用户新增自定义参数</summary>
    bool AllowAdd { get; }

    /// <summary>返回此分区预定义的配置项</summary>
    IEnumerable<ConfigSectionItem> GetItems();
}

/// <summary>
/// 配置分区中的单个项目
/// </summary>
public class ConfigSectionItem
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Value { get; set; } = "";
    public string Description { get; set; } = "";
}
