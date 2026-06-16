using System.ComponentModel;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Host.Tasks;
using MESFramework.Infrastructure.Tasks;

/// <summary>
/// 示例任务1：设备心跳通信
/// </summary>
public class DeviceHeartbeatTask : EnumTaskModuleBase<DeviceHeartbeatTask.StepId>
{
    public enum StepId
    {
        [Description("建立连接")]    Connect = 0,
        [Description("协议握手")]    Handshake = 1,
        [Description("读取设备状态")] ReadStatus = 2,
        [Description("发送心跳")]    Heartbeat = 3,
        [Description("断开连接")]    Disconnect = 4,
    }

    private int _heartbeatCount;

    public DeviceHeartbeatTask(ILogService logger) : base("设备心跳通信", logger) { }

    protected override async Task<StepResult> ExecuteStepAsync(StepId step, CancellationToken ct)
    {
        switch (step)
        {
            case StepId.Connect:
                Logger.Info(category: "Task", message: "[设备通信] 正在连接 PLC 192.168.1.10:502 ...");
                await Task.Delay(800, ct);
                Logger.Info(category: "Task", message: "[设备通信] 连接成功");
                return StepResult.Ok();
            case StepId.Handshake:
                Logger.Debug(category: "Task", message: "[设备通信] 发送握手报文...");
                await Task.Delay(400, ct);
                Logger.Info(category: "Task", message: "[设备通信] 握手完成，协议版本 v2.1");
                return StepResult.Ok();
            case StepId.ReadStatus:
                Logger.Debug(category: "Task", message: "[设备通信] 读取 D100-D110...");
                await Task.Delay(300, ct);
                Logger.Info(category: "Task", message: "[设备通信] 状态: 运行中 | 温度: 36.5°C | 电压: 24.1V");
                return StepResult.Ok();
            case StepId.Heartbeat:
                _heartbeatCount++;
                Logger.Debug(category: "Task", message: $"[设备通信] 心跳 #{_heartbeatCount} 发送");
                await Task.Delay(600, ct);
                Logger.Debug(category: "Task", message: $"[设备通信] 心跳 #{_heartbeatCount} 应答正常");
                if (_heartbeatCount % 3 == 0)
                {
                    Logger.Info(category: "Task", message: "[设备通信] 周期性检查，跳回读取状态");
                    return StepResult.JumpTo((int)StepId.ReadStatus);
                }
                return StepResult.Ok();
            case StepId.Disconnect:
                await Task.Delay(200, ct);
                Logger.Info(category: "Task", message: "[设备通信] 连接已断开");
                return StepResult.FailTo((int)StepId.Connect);
            default:
                return StepResult.Ok();
        }
    }
}
