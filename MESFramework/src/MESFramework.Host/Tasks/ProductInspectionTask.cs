using System.ComponentModel;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Host.Tasks;
using MESFramework.Infrastructure.Tasks;

/// <summary>
/// 示例任务3：产品视觉检测
/// </summary>
public class ProductInspectionTask : EnumTaskModuleBase<ProductInspectionTask.StepId>
{
    public enum StepId
    {
        [Description("加载检测配方")] LoadRecipe = 0,
        [Description("触发相机拍照")] CaptureImage = 1,
        [Description("图像分析")]    AnalyzeImage = 2,
        [Description("结果判定")]    JudgeResult = 3,
        [Description("上报结果")]    ReportResult = 4
    }

    private int _total;
    private int _pass;
    private int _fail;

    public ProductInspectionTask(ILogService logger) : base("产品视觉检测", logger) { }

    protected override async Task<StepResult> ExecuteStepAsync(StepId step, CancellationToken ct)
    {
        switch (step)
        {
            case StepId.LoadRecipe:
                Logger.Info(category: "Task", message: "[视觉检测] 加载配方: Profile_A_v3.json");
                await Task.Delay(400, ct);
                Logger.Info(category: "Task", message: "[视觉检测] 配方就绪，检测项: 5，阈值: 0.95");
                return StepResult.Ok();
            case StepId.CaptureImage:
                Logger.Debug(category: "Task", message: "[视觉检测] 触发 Cognex 相机...");
                await Task.Delay(500, ct);
                Logger.Debug(category: "Task", message: "[视觉检测] 图像采集完成 2448x2048，45ms");
                return StepResult.Ok();
            case StepId.AnalyzeImage:
                Logger.Debug(category: "Task", message: "[视觉检测] Blob 分析...");
                await Task.Delay(300, ct);
                Logger.Debug(category: "Task", message: "[视觉检测] 边缘检测...");
                await Task.Delay(250, ct);
                Logger.Debug(category: "Task", message: "[视觉检测] 模板匹配...");
                await Task.Delay(350, ct);
                var score = 0.85 + new Random().NextDouble() * 0.15;
                Logger.Info(category: "Task", message: $"[视觉检测] 匹配度: {score:F4}");
                return StepResult.Ok();
            case StepId.JudgeResult:
                _total++;
                await Task.Delay(100, ct);
                if (new Random().NextDouble() > 0.15)
                {
                    _pass++;
                    Logger.Info(category: "Task", message: $"[视觉检测] PASS  (合格 {_pass}/{_total})");
                }
                else
                {
                    _fail++;
                    Logger.Warn(category: "Task", message: $"[视觉检测] FAIL  (不良 {_fail}/{_total})");
                }
                return StepResult.Ok();
            case StepId.ReportResult:
                Logger.Debug(category: "Task", message: "[视觉检测] 上报 MES...");
                await Task.Delay(200, ct);
                var rate = (double)_pass / Math.Max(1, _total) * 100;
                Logger.Info(category: "Task", message: $"[视觉检测] 统计: 检测 {_total} | 合格 {_pass} | 不合格 {_fail} | 良率 {rate:F1}%");
                if (_fail >= 2 && _pass == 0)
                {
                    Logger.Warn(category: "Task", message: "[视觉检测] 连续不良，停机！");
                    return StepResult.Fail();
                }
                return StepResult.Ok();
            default:
                return StepResult.Ok();
        }
    }
}
