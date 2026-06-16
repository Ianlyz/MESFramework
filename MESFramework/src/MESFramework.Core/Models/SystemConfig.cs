using MESFramework.Core.Attributes;
using MESFramework.Core.Enums;

namespace MESFramework.Core.Models;

/// <summary>
/// 系统配置参数实体类 - 属性通过 ConfigItemAttribute 标注后自动在配置界面生成对应控件
/// </summary>
public class SystemConfig
{
    [ConfigItem(DisplayName = "设备名称", Group = "基本设置", Order = 1, Permission = ConfigPermission.Engineer)]
    public string DeviceName { get; set; } = "自动化设备-01";

    [ConfigItem(DisplayName = "设备编号", Group = "基本设置", Order = 2, Permission = ConfigPermission.Engineer)]
    public string DeviceId { get; set; } = "DEV-001";

    [ConfigItem(DisplayName = "通信端口", Group = "通信设置", Order = 3, Permission = ConfigPermission.Engineer, Description = "PLC通信端口号")]
    public int CommunicationPort { get; set; } = 502;

    [ConfigItem(DisplayName = "通信超时(ms)", Group = "通信设置", Order = 4, Permission = ConfigPermission.Engineer)]
    public int CommunicationTimeout { get; set; } = 3000;

    [ConfigItem(DisplayName = "心跳间隔(ms)", Group = "通信设置", Order = 5, Permission = ConfigPermission.Engineer)]
    public int HeartbeatInterval { get; set; } = 1000;

    [ConfigItem(DisplayName = "数据采集周期(ms)", Group = "采集设置", Order = 6, Permission = ConfigPermission.Engineer)]
    public int DataCollectionCycle { get; set; } = 500;

    [ConfigItem(DisplayName = "最大重试次数", Group = "采集设置", Order = 7, Permission = ConfigPermission.Engineer)]
    public int MaxRetryCount { get; set; } = 3;

    [ConfigItem(DisplayName = "日志保留天数", Group = "系统设置", Order = 8, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public int LogRetentionDays { get; set; } = 30;

    [ConfigItem(DisplayName = "最大日志文件大小(MB)", Group = "系统设置", Order = 9, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public int MaxLogFileSizeMB { get; set; } = 100;

    [ConfigItem(DisplayName = "启用自动备份", Group = "系统设置", Order = 10, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public bool EnableAutoBackup { get; set; } = true;

    [ConfigItem(DisplayName = "备份路径", Group = "系统设置", Order = 11, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public string BackupPath { get; set; } = @"C:\MESBackup";

    [ConfigItem(DisplayName = "视觉服务地址", Group = "视觉设置", Order = 12, Permission = ConfigPermission.Engineer)]
    public string VisionServiceAddress { get; set; } = "192.168.1.100";

    [ConfigItem(DisplayName = "视觉服务端口", Group = "视觉设置", Order = 13, Permission = ConfigPermission.Engineer)]
    public int VisionServicePort { get; set; } = 8080;
}
