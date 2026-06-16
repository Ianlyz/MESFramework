using Prism.Ioc;
using Prism.Modularity;
using Prism.Services.Dialogs;
using MESFramework.Module.Vision.Views;

namespace MESFramework.Module.Vision;

public class VisionModule : IModule
{
    public void OnInitialized(IContainerProvider containerProvider) { }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterDialog<VisionDialog, ViewModels.VisionDialogViewModel>("VisionDialog");
        containerRegistry.RegisterForNavigation<Views.VisionView, ViewModels.VisionViewModel>("VisionView");
    }
}
