using Prism.Ioc;
using Prism.Modularity;
using Prism.Services.Dialogs;
using MESFramework.Module.Login.Views;

namespace MESFramework.Module.Login;

public class LoginModule : IModule
{
    public void OnInitialized(IContainerProvider containerProvider)
    {
    }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterDialog<LoginDialog, ViewModels.LoginDialogViewModel>("LoginDialog");
    }
}
