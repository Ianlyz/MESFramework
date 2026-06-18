using MESFramework;
using MESFramework.Core.Interfaces;
using MESFramework.Host.Models;
using MESFramework.Host.Tasks;
using MESFramework.Host.Views;
using Prism.Ioc;

namespace MESFramework.Host;

public class App : FrameworkBootstrapper
{
    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        base.RegisterTypes(containerRegistry);
        containerRegistry.RegisterSingleton<ConfigSectionBase, GeneralSettings>();
        containerRegistry.RegisterSingleton<ConfigSectionBase, CommunicationSettings>();
        containerRegistry.RegisterSingleton<ConfigSectionBase, CollectionSettings>();
        containerRegistry.RegisterSingleton<ConfigSectionBase, VisionSettings>();
    }

    protected override void RegisterTasks(ITaskManager taskManager, ILogService logService)
    {
        var configService = Container.Resolve<IConfigurationService>();
        taskManager.RegisterTask(new DeviceHeartbeatTask(logService));
        taskManager.RegisterTask(new DataCollectionTask(logService, configService));
        taskManager.RegisterTask(new ProductInspectionTask(logService));
        taskManager.RegisterTask(new TestTask(logService));
    }

    protected override void RegisterViews(INavigationService navService, IContainerProvider container)
    {
        AddNavigationView<MonitorView>("MonitorView", "设备监控", "📡");
    }
}
