using MESFramework.Core.Interfaces;

namespace MESFramework.Host.Models;

/// <summary>
/// ??????????? ConfigSectionBase ?????
/// </summary>
public class GeneralSettings : ConfigSectionBase
{
    public override string SectionName => "通用设置";

    public override IEnumerable<ConfigSectionItem> GetItems()
    {
        yield return new ConfigSectionItem
        {
            Key = "SiteName",
            DisplayName = "工厂名称",
            Value = "智能制造中心",
            Description = "工厂/生产线名称"
        };
        yield return new ConfigSectionItem
        {
            Key = "ShiftMode",
            DisplayName = "班次模式",
            Value = "两班制",
            Description = "两班制 / 三班制"
        };
        yield return new ConfigSectionItem
        {
            Key = "Language",
            DisplayName = "界面语言",
            Value = "zh-CN",
            Description = "zh-CN / en-US"
        };
    }
}
