namespace MESFramework.Core.Interfaces;

/// <summary>
/// ?????????Host ????????????????
/// </summary>
public interface IConfigSectionProvider
{
    /// <summary>??????? Tab ??</summary>
    string SectionName { get; }

    /// <summary>????????????</summary>
    IEnumerable<ConfigSectionItem> GetItems();
}

/// <summary>
/// ??????????
/// </summary>
public class ConfigSectionItem
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Value { get; set; } = "";
    public string Description { get; set; } = "";
}
