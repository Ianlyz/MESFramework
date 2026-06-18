using System.ComponentModel;
using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Host.Tasks;
using MESFramework.Infrastructure.Tasks;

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

    private readonly IConfigurationService _configService;
    private int _round;

    public DataCollectionTask(ILogService logger, IConfigurationService configService)
        : base("传感器采集", logger)
    {
        _configService = configService;
    }

    protected override async Task<InitializeResult> OnInitializeAsync(CancellationToken ct)
    {
        var config = _configService.GetConfig();
        await Task.Delay(5000, ct);
        Logger.TaskInfo($"[数据采集] 启动初始化：采集周期 {config.DataCollectionCycle}ms，重试 {config.MaxRetryCount} 次");
        return InitializeResult.OK;
    }

    protected override async Task<StepResult> ExecuteStepAsync(StepId step, CancellationToken ct)
    {
        var config = _configService.GetConfig();

        switch (step)
        {
            case StepId.Initialize:
                Logger.TaskInfo("[数据采集] 初始化 ADC 采集卡...");
                Logger.TaskInfo($"[数据采集] 读取配置 — 采集周期: {config.DataCollectionCycle}ms, 重试次数: {config.MaxRetryCount}");

                // 示例：读取自定义配置
                if (config.CustomSettings.TryGetValue("采集设置", out var custom))
                {
                    foreach (var (key, val) in custom)
                        Logger.TaskDebug($"[数据采集] 自定义参数 [{key}] = {val}");
                }

                await Task.Delay(500, ct);
                Logger.TaskInfo("[数据采集] 初始化完成，通道数: 8");
                return StepResult.Next();

            case StepId.Calibrate:
                Logger.TaskDebug("[数据采集] CH0-CH3 校准...");
                await Task.Delay(400, ct);
                Logger.TaskDebug("[数据采集] CH4-CH7 校准...");
                await Task.Delay(300, ct);
                Logger.TaskInfo("[数据采集] 校准完毕，误差 < 0.1%");
                return StepResult.Next();

            case StepId.Collect:
                _round++;
                var random = new Random();
                var values = Enumerable.Range(0, 8)
                    .Select(ch => (random.NextDouble() * 5.0).ToString("F3"))
                    .ToArray();
                Logger.TaskInfo($"[数据采集] 第 {_round} 轮: [{string.Join(", ", values)}] V");
                await Task.Delay(config.DataCollectionCycle, ct);
                return StepResult.Next();

            case StepId.Analyze:
                Logger.TaskDebug("[数据采集] 计算统计指标...");
                await Task.Delay(300, ct);
                Logger.TaskInfo($"[数据采集] 累计 {_round} 轮，均值 2.512V，标准差 0.832V");
                if (_round % 5 == 0)
                {
                    Logger.TaskInfo("[数据采集] 已满 5 轮，跳转存储");
                    return StepResult.Goto((int)StepId.Save);
                }
                return StepResult.Goto((int)StepId.Collect);

            case StepId.Save:
                Logger.TaskDebug("[数据采集] 写入数据库...");
                await Task.Delay(200, ct);
                Logger.TaskInfo($"[数据采集] {_round} 轮数据已存储");
                _round = 0;
                return StepResult.Error("本轮采集完成");

            default:
                return StepResult.Next();
        }
    }
}

