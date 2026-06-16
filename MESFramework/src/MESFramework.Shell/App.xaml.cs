using System.Windows;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Modularity;
using MESFramework.Core.Interfaces;
using MESFramework.Infrastructure.Services;
using MESFramework.Infrastructure.Logging;
using MESFramework.Infrastructure.Communication;
using MESFramework.Infrastructure.Tasks;
using MESFramework.Shell.Views;

namespace MESFramework.Shell;

public class App : PrismApplication
{
    protected override void OnStartup(StartupEventArgs e)
    {
        LoadApplicationResources();
        base.OnStartup(e);
    }

    private void LoadApplicationResources()
    {
        try
        {
            var resourceDict = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/MESFramework.Shell;component/Resources/Styles.xaml", UriKind.Absolute)
            };
            Resources.MergedDictionaries.Add(resourceDict);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to load resources: {ex.Message}");
        }
    }

    protected override Window CreateShell()
    {
        return Container.Resolve<MainWindow>();
    }

    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        // 核心服务
        containerRegistry.RegisterSingleton<IAuthenticationService, AuthenticationService>();
        containerRegistry.RegisterSingleton<IConfigurationService, ConfigurationService>();
        containerRegistry.RegisterSingleton<ITaskManager, TaskManager>();
        containerRegistry.RegisterSingleton<ILogService, Log4NetService>();
        containerRegistry.RegisterSingleton<CommunicationService>();

        // 注册自定义对话框宿主窗口
        containerRegistry.RegisterDialogWindow<DialogWindow>();
    }

    protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
    {
        moduleCatalog.AddModule<Module.Login.LoginModule>();
        moduleCatalog.AddModule<Module.Config.ConfigModule>();
        moduleCatalog.AddModule<Module.Vision.VisionModule>();
        moduleCatalog.AddModule<Module.TaskManagement.TaskManagementModule>();
        moduleCatalog.AddModule<Module.Log.LogModule>();
        moduleCatalog.AddModule<Module.Production.ProductionModule>();
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();

        // 注册示例任务到任务管理器
        var taskManager = Container.Resolve<ITaskManager>();
        var logService = Container.Resolve<ILogService>();

        taskManager.RegisterTask(new DeviceHeartbeatTask(logService));
        taskManager.RegisterTask(new DataCollectionTask(logService));
        taskManager.RegisterTask(new ProductInspectionTask(logService));

        logService.Info("系统初始化完成，已注册 3 个任务模块");
    }
}
