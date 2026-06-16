using System.Text.Json.Serialization;
using MESFramework.Core.Attributes;
using MESFramework.Core.Interfaces;

namespace MESFramework.Host.Models;

/// <summary>
/// ???????????????????
/// </summary>
public class GeneralSettings : ConfigSectionBase
{
    public override string SectionName => "通用设置";

    [ConfigItem(DisplayName = "工厂名称", Order = 1, Description = "工厂/生产线名称")]
    public string SiteName { get; set; } = "智能制造中心";

    [ConfigItem(DisplayName = "班次模式", Order = 2, Description = "两班制 / 三班制")]
    public ShiftMode ShiftMode { get; set; } = ShiftMode.TwoShift;

    [ConfigItem(DisplayName = "界面语言", Order = 3, Description = "zh-CN / en-US")]
    public string Language { get; set; } = "zh-CN";

    [ConfigItem(DisplayName = "启用设备监控", Order = 4)]
    public bool EnableMonitoring { get; set; } = true;

    [ConfigItem(DisplayName = "采样周期(ms)", Order = 5)]
    public int SampleInterval { get; set; } = 100;

    [ConfigItem(DisplayName = "标签列表", Order = 6, Description = "JSON 数组")]
    public List<string> Tags { get; set; } = new() { "MES", "WPF", "Prism" };
}

public enum ShiftMode
{
    [JsonPropertyName("两班制")]
    TwoShift,
    [JsonPropertyName("三班制")]
    ThreeShift
}
