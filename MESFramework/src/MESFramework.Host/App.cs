using MESFramework;
using MESFramework.Core.Interfaces;
using MESFramework.Host.Tasks;
using MESFramework.Host.Views;
using Prism.Ioc;

namespace MESFramework.Host;

public class App : FrameworkBootstrapper
{
    protected override void RegisterTasks(ITaskManager taskManager, ILogService logService)
    {
        taskManager.RegisterTask(new DeviceHeartbeatTask(logService));
        taskManager.RegisterTask(new DataCollectionTask(logService));
        taskManager.RegisterTask(new ProductInspectionTask(logService));
    }

    protected override void RegisterViews(INavigationService navService, IContainerProvider container)
    {
        AddNavigationView<MonitorView>("MonitorView", "设备监控", "\U0001F4E1");
    }
}
