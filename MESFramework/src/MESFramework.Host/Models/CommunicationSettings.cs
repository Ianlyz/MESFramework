using MESFramework.Core.Attributes;
using MESFramework.Core.Interfaces;

namespace MESFramework.Host.Models;

/// <summary>
/// ??????PLC/Modbus ?????
/// </summary>
public class CommunicationSettings : ConfigSectionBase
{
    public override string SectionName => "通信设置";

    [ConfigItem(DisplayName = "通信协议", Order = 1, Description = "ModbusTcp / SiemensS7 / MitsubishiMC")]
    public CommProtocol Protocol { get; set; } = CommProtocol.ModbusTcp;

    [ConfigItem(DisplayName = "PLC IP 地址", Order = 2)]
    public string PlcIpAddress { get; set; } = "192.168.1.10";

    [ConfigItem(DisplayName = "端口号", Order = 3)]
    public int Port { get; set; } = 502;

    [ConfigItem(DisplayName = "超时时间(ms)", Order = 4)]
    public int Timeout { get; set; } = 3000;

    [ConfigItem(DisplayName = "重连间隔(ms)", Order = 5)]
    public int ReconnectInterval { get; set; } = 5000;

    [ConfigItem(DisplayName = "启用心跳检测", Order = 6)]
    public bool EnableHeartbeat { get; set; } = true;

    [ConfigItem(DisplayName = "心跳寄存器地址", Order = 7, Description = "Modbus 保持寄存器地址")]
    public int HeartbeatRegister { get; set; } = 40001;

    [ConfigItem(DisplayName = "读取寄存器列表", Order = 8, Description = "JSON 数组，每个元素为寄存器地址")]
    public List<int> ReadRegisters { get; set; } = new() { 40001, 40002, 40010, 40011 };
}

public enum CommProtocol
{
    ModbusTcp,
    SiemensS7,
    MitsubishiMC
}
