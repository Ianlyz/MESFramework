using System.Windows;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Modularity;
using MESFramework.Core.Interfaces;
using MESFramework.Infrastructure.Services;
using MESFramework.Infrastructure.Logging;
using MESFramework.Infrastructure.Communication;
using MESFramework.Shell.Views;

namespace MESFramework;

public abstract class FrameworkBootstrapper : PrismApplication
{
    private INavigationService _navService = null!;
    private IConfigurationService _configService = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        LoadPluginResources();
        base.OnStartup(e);
    }

    private void LoadPluginResources()
    {
        try
        {
            var resourceDict = new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/MESFramework.Plugin;component/Shell/Resources/Styles.xaml", UriKind.Absolute)
            };
            Resources.MergedDictionaries.Add(resourceDict);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[FrameworkBootstrapper] Failed to load resources: {ex.Message}");
        }
    }

    protected override Window CreateShell()
    {
        return Container.Resolve<MainWindow>();
    }

    protected override void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterSingleton<IAuthenticationService, AuthenticationService>();
        containerRegistry.RegisterSingleton<IConfigurationService, ConfigurationService>();
        containerRegistry.RegisterSingleton<ITaskManager, TaskManager>();
        containerRegistry.RegisterSingleton<ILogService, Log4NetService>();
        containerRegistry.RegisterSingleton<CommunicationService>();
        containerRegistry.RegisterSingleton<INavigationService, NavigationServiceImpl>();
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

        var taskManager = Container.Resolve<ITaskManager>();
        var logService = Container.Resolve<ILogService>();
        _navService = Container.Resolve<INavigationService>();
        _configService = Container.Resolve<IConfigurationService>();

        RegisterBuiltinNavigation();
        RegisterViews(_navService, Container);
        ApplyNavigationOrder();
        RegisterTasks(taskManager, logService);
        _ = Task.Run(() => InitializeTasksAsync(taskManager, logService));

        logService.Info($"系统初始化完成，导航项: {_navService.Items.Count}，任务: {taskManager.Tasks.Count}");
    }

    private static async Task InitializeTasksAsync(ITaskManager taskManager, ILogService logService)
    {
        try
        {
            await taskManager.InitializeAllAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logService.Error($"任务初始化失败: {ex.Message}", ex);
        }
    }

    private void RegisterBuiltinNavigation()
    {
        _navService.AddItem("\u89c6\u89c9\u754c\u9762", "VisionView", "\uE890");
        _navService.AddItem("\u4efb\u52a1\u754c\u9762", "TaskView", "\uE8FD");
        _navService.AddItem("\u7cfb\u7edf\u4e8b\u4ef6", "SystemLogView", "\uE8A5");
        _navService.AddItem("\u751f\u4ea7\u754c\u9762", "ProductionView", "\uE9D2");
    }

    private void ApplyNavigationOrder()
    {
        var config = _configService.GetConfig();
        if (string.IsNullOrWhiteSpace(config.NavigationOrder)) return;

        var order = config.NavigationOrder
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        _navService.SortByOrder(order);
    }

    protected abstract void RegisterTasks(ITaskManager taskManager, ILogService logService);

    protected virtual void RegisterViews(INavigationService navService, IContainerProvider container) { }

    protected void AddNavigationView<TView>(string viewName, string displayName, string icon = "")
        where TView : UIElement
    {
        ((IContainerRegistry)Container).RegisterForNavigation<TView>(viewName);
        _navService.AddItem(displayName, viewName, icon);
    }
}
