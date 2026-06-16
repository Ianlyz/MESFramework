using Prism.Ioc;
using Prism.Modularity;
using MESFramework.Module.Log.Views;

namespace MESFramework.Module.Log;

public class LogModule : IModule
{
    public void OnInitialized(IContainerProvider containerProvider) { }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<LogView, ViewModels.LogViewModel>("LogView");
    }
}
