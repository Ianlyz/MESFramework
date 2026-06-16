using MESFramework.Core.Attributes;
using MESFramework.Core.Interfaces;

namespace MESFramework.Host.Models;

/// <summary>
/// ??????????????
/// </summary>
public class CollectionSettings : ConfigSectionBase
{
    public override string SectionName => "采集设置";

    [ConfigItem(DisplayName = "采集模式", Order = 1, Description = "定时 / 事件触发")]
    public CollectionMode Mode { get; set; } = CollectionMode.Timed;

    [ConfigItem(DisplayName = "采集周期(ms)", Order = 2)]
    public int Cycle { get; set; } = 500;

    [ConfigItem(DisplayName = "批量大小", Order = 3, Description = "每批采集的数据点数量")]
    public int BatchSize { get; set; } = 100;

    [ConfigItem(DisplayName = "启用缓冲区", Order = 4)]
    public bool EnableBuffer { get; set; } = true;

    [ConfigItem(DisplayName = "缓冲区大小", Order = 5, Description = "最大缓冲条数")]
    public int BufferCapacity { get; set; } = 10000;

    [ConfigItem(DisplayName = "采集通道", Order = 6, Description = "JSON 数组，每个元素为通道名称")]
    public List<string> Channels { get; set; } = new() { "温度", "压力", "流量", "液位" };

    [ConfigItem(DisplayName = "存储策略", Order = 7)]
    public StorageConfig Storage { get; set; } = new();
}

public enum CollectionMode { Timed, EventTrigger }

/// <summary>
/// ????????????
/// </summary>
public class StorageConfig
{
    public string Type { get; set; } = "Local";
    public string Path { get; set; } = @"D:\MESData";
    public int MaxFileSizeMB { get; set; } = 500;
}
