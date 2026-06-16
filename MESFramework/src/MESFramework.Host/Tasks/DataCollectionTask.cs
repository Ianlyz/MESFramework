using System.ComponentModel;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Host.Tasks;
using MESFramework.Infrastructure.Tasks;

/// <summary>
/// 示例任务2：传感器数据采集
/// </summary>
public class DataCollectionTask : EnumTaskModuleBase<DataCollectionTask.StepId>
{
    public enum StepId
    {
        [Description("初始化采集模块")] Initialize = 0,
        [Description("校准传感器")]    Calibrate = 1,
        [Description("采集数据")]      Collect = 2,
        [Description("统计分析")]      Analyze = 3,
        [Description("存储结果")]      Save = 4
    }

    private int _round;

    public DataCollectionTask(ILogService logger) : base("传感器采集", logger) { }

    protected override async Task<StepResult> ExecuteStepAsync(StepId step, CancellationToken ct)
    {
        switch (step)
        {
            case StepId.Initialize:
                Logger.Info(category: "Task", message: "[数据采集] 初始化 ADC 采集卡...");
                await Task.Delay(500, ct);
                Logger.Info(category: "Task", message: "[数据采集] 初始化完成，通道数: 8");
                return StepResult.Ok();
            case StepId.Calibrate:
                Logger.Debug(category: "Task", message: "[数据采集] CH0-CH3 校准...");
                await Task.Delay(400, ct);
                Logger.Debug(category: "Task", message: "[数据采集] CH4-CH7 校准...");
                await Task.Delay(300, ct);
                Logger.Info(category: "Task", message: "[数据采集] 校准完毕，误差 < 0.1%");
                return StepResult.Ok();
            case StepId.Collect:
                _round++;
                var random = new Random();
                var values = Enumerable.Range(0, 8)
                    .Select(ch => (random.NextDouble() * 5.0).ToString("F3"))
                    .ToArray();
                Logger.Info(category: "Task", message: $"[数据采集] 第 {_round} 轮: [{string.Join(", ", values)}] V");
                await Task.Delay(700, ct);
                return StepResult.Ok();
            case StepId.Analyze:
                Logger.Debug(category: "Task", message: "[数据采集] 计算统计指标...");
                await Task.Delay(300, ct);
                Logger.Info(category: "Task", message: $"[数据采集] 累计 {_round} 轮，均值 2.512V，标准差 0.832V");
                if (_round % 5 == 0)
                {
                    Logger.Info(category: "Task", message: "[数据采集] 已满 5 轮，跳转存储");
                    return StepResult.JumpTo((int)StepId.Save);
                }
                return StepResult.JumpTo((int)StepId.Collect);
            case StepId.Save:
                Logger.Debug(category: "Task", message: "[数据采集] 写入数据库...");
                await Task.Delay(200, ct);
                Logger.Info(category: "Task", message: $"[数据采集] {_round} 轮数据已存储");
                _round = 0;
                return StepResult.Fail();
            default:
                return StepResult.Ok();
        }
    }
}
