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

        // 1. 注册框架内置导航项
        RegisterBuiltinNavigation();

        // 2. 让使用者注册自定义界面
        RegisterViews(_navService, Container);

        // 3. 按配置排序导航列表（在 UI 加载前完成）
        ApplyNavigationOrder();

        // 4. 注册自定义任务
        RegisterTasks(taskManager, logService);

        logService.Info($"系统初始化完成，导航项: {_navService.Items.Count}，任务: {taskManager.Tasks.Count}");
    }

    private void RegisterBuiltinNavigation()
    {
        _navService.AddItem("视觉界面", "VisionView", "\U0001F441");
        _navService.AddItem("任务界面", "TaskView", "\u2699");
        _navService.AddItem("日志界面", "LogView", "\U0001F4CB");
        _navService.AddItem("生产界面", "ProductionView", "\U0001F4CA");
    }

    private void ApplyNavigationOrder()
    {
        var config = _configService.GetConfig();
        if (string.IsNullOrWhiteSpace(config.NavigationOrder)) return;

        var order = config.NavigationOrder
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        _navService.SortByOrder(order);
    }

    // ============ 使用者 API ============

    protected abstract void RegisterTasks(ITaskManager taskManager, ILogService logService);

    protected virtual void RegisterViews(INavigationService navService, IContainerProvider container) { }

    protected void AddNavigationView<TView>(string viewName, string displayName, string icon = "")
        where TView : UIElement
    {
        ((IContainerRegistry)Container).RegisterForNavigation<TView>(viewName);
        _navService.AddItem(displayName, viewName, icon);
    }
}
