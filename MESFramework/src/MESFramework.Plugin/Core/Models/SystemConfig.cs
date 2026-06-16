using MESFramework.Core.Attributes;
using MESFramework.Core.Enums;

namespace MESFramework.Core.Models;

public class SystemConfig
{
    [ConfigItem(DisplayName = "\u8bbe\u5907\u540d\u79f0", Group = "\u57fa\u672c\u8bbe\u7f6e", Order = 1, Permission = ConfigPermission.Engineer)]
    public string DeviceName { get; set; } = "\u81ea\u52a8\u5316\u8bbe\u5907-01";

    [ConfigItem(DisplayName = "\u8bbe\u5907\u7f16\u53f7", Group = "\u57fa\u672c\u8bbe\u7f6e", Order = 2, Permission = ConfigPermission.Engineer)]
    public string DeviceId { get; set; } = "DEV-001";

    [ConfigItem(DisplayName = "\u9ed8\u8ba4\u542f\u52a8\u754c\u9762", Group = "\u57fa\u672c\u8bbe\u7f6e", Order = 3, Permission = ConfigPermission.Engineer,
        ControlType = ConfigControlType.ComboBox)]
    public string DefaultViewName { get; set; } = "MonitorView";

    [ConfigItem(DisplayName = "\u754c\u9762\u5217\u8868\u6392\u5e8f", Group = "\u57fa\u672c\u8bbe\u7f6e", Order = 4, Permission = ConfigPermission.Engineer,
        ControlType = ConfigControlType.NavigationOrder)]
    public string NavigationOrder { get; set; } = "MonitorView,VisionView,TaskView,SystemLogView,ProductionView";

    [ConfigItem(DisplayName = "\u901a\u4fe1\u7aef\u53e3", Group = "\u901a\u4fe1\u8bbe\u7f6e", Order = 10, Permission = ConfigPermission.Engineer, Description = "PLC\u901a\u4fe1\u7aef\u53e3\u53f7")]
    public int CommunicationPort { get; set; } = 502;

    [ConfigItem(DisplayName = "\u901a\u4fe1\u8d85\u65f6(ms)", Group = "\u901a\u4fe1\u8bbe\u7f6e", Order = 11, Permission = ConfigPermission.Engineer)]
    public int CommunicationTimeout { get; set; } = 3000;

    [ConfigItem(DisplayName = "\u5fc3\u8df3\u95f4\u9694(ms)", Group = "\u901a\u4fe1\u8bbe\u7f6e", Order = 12, Permission = ConfigPermission.Engineer)]
    public int HeartbeatInterval { get; set; } = 1000;

    [ConfigItem(DisplayName = "\u6570\u636e\u91c7\u96c6\u5468\u671f(ms)", Group = "\u91c7\u96c6\u8bbe\u7f6e", Order = 20, Permission = ConfigPermission.Engineer)]
    public int DataCollectionCycle { get; set; } = 500;

    [ConfigItem(DisplayName = "\u6700\u5927\u91cd\u8bd5\u6b21\u6570", Group = "\u91c7\u96c6\u8bbe\u7f6e", Order = 21, Permission = ConfigPermission.Engineer)]
    public int MaxRetryCount { get; set; } = 3;

    [ConfigItem(DisplayName = "\u65e5\u5fd7\u4fdd\u7559\u5929\u6570", Group = "\u7cfb\u7edf\u8bbe\u7f6e", Order = 30, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public int LogRetentionDays { get; set; } = 30;

    [ConfigItem(DisplayName = "\u6700\u5927\u65e5\u5fd7\u6587\u4ef6\u5927\u5c0f(MB)", Group = "\u7cfb\u7edf\u8bbe\u7f6e", Order = 31, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public int MaxLogFileSizeMB { get; set; } = 100;

    [ConfigItem(DisplayName = "\u542f\u7528\u81ea\u52a8\u5907\u4efd", Group = "\u7cfb\u7edf\u8bbe\u7f6e", Order = 32, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public bool EnableAutoBackup { get; set; } = true;

    [ConfigItem(DisplayName = "\u5907\u4efd\u8def\u5f84", Group = "\u7cfb\u7edf\u8bbe\u7f6e", Order = 33, Permission = ConfigPermission.Developer, IsSystemParameter = true)]
    public string BackupPath { get; set; } = @"C:\MESBackup";

    [ConfigItem(DisplayName = "\u89c6\u89c9\u670d\u52a1\u5730\u5740", Group = "\u89c6\u89c9\u8bbe\u7f6e", Order = 40, Permission = ConfigPermission.Engineer)]
    public string VisionServiceAddress { get; set; } = "192.168.1.100";

    [ConfigItem(DisplayName = "\u89c6\u89c9\u670d\u52a1\u7aef\u53e3", Group = "\u89c6\u89c9\u8bbe\u7f6e", Order = 41, Permission = ConfigPermission.Engineer)]
    public int VisionServicePort { get; set; } = 8080;
}
