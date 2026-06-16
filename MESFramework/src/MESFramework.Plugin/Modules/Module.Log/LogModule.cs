using Prism.Ioc;
using Prism.Modularity;
using Prism.Regions;
using MESFramework.Module.Log.Views;

namespace MESFramework.Module.Log;

public class LogModule : IModule
{
    private readonly IRegionManager _regionManager;

    public LogModule(IRegionManager regionManager)
    {
        _regionManager = regionManager;
    }

    public void OnInitialized(IContainerProvider containerProvider)
    {
        _regionManager.RegisterViewWithRegion("LogRegion", typeof(RuntimeLogView));
    }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<LogView, ViewModels.LogViewModel>("SystemLogView");
        containerRegistry.Register<RuntimeLogView>();
    }
}
