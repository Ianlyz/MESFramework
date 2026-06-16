using Prism.Ioc;
using Prism.Modularity;
using Prism.Services.Dialogs;
using MESFramework.Module.Config.Views;

namespace MESFramework.Module.Config;

public class ConfigModule : IModule
{
    public void OnInitialized(IContainerProvider containerProvider)
    {
    }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterDialog<ConfigDialog, ViewModels.ConfigDialogViewModel>("ConfigDialog");
    }
}
