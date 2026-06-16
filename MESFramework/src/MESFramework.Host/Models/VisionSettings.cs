using MESFramework.Core.Attributes;
using MESFramework.Core.Interfaces;

namespace MESFramework.Host.Models;

/// <summary>
/// ????????????????
/// </summary>
public class VisionSettings : ConfigSectionBase
{
    public override string SectionName => "视觉设置";

    [ConfigItem(DisplayName = "视觉引擎", Order = 1, Description = "Halcon / OpenCV / VisionPro")]
    public VisionEngine Engine { get; set; } = VisionEngine.Halcon;

    [ConfigItem(DisplayName = "相机 IP", Order = 2)]
    public string CameraIp { get; set; } = "192.168.1.20";

    [ConfigItem(DisplayName = "相机端口", Order = 3)]
    public int CameraPort { get; set; } = 8000;

    [ConfigItem(DisplayName = "分辨率", Order = 4, Description = "宽x高")]
    public string Resolution { get; set; } = "2448x2048";

    [ConfigItem(DisplayName = "暴光时间(μs)", Order = 5)]
    public int ExposureTime { get; set; } = 500;

    [ConfigItem(DisplayName = "增益(dB)", Order = 6)]
    public double Gain { get; set; } = 1.0;

    [ConfigItem(DisplayName = "触发模式", Order = 7, Description = "软触发 / 硬触发")]
    public TriggerMode Trigger { get; set; } = TriggerMode.Software;

    [ConfigItem(DisplayName = "启用自动对焦", Order = 8)]
    public bool EnableAutoFocus { get; set; } = false;

    [ConfigItem(DisplayName = "检测区域(ROI)", Order = 9, Description = "JSON 对象 {X,Y,Width,Height}")]
    public RoiRegion DetectionRoi { get; set; } = new();

    [ConfigItem(DisplayName = "检测算法列表", Order = 10, Description = "JSON 数组")]
    public List<string> Algorithms { get; set; } = new() { "边缘检测", "模板匹配", "缺陷检测" };
}

public enum VisionEngine { Halcon, OpenCV, VisionPro }
public enum TriggerMode { Software, Hardware }

/// <summary>
/// ??????ROI ??
/// </summary>
public class RoiRegion
{
    public int X { get; set; } = 0;
    public int Y { get; set; } = 0;
    public int Width { get; set; } = 800;
    public int Height { get; set; } = 600;
}
