using Prism.Ioc;
using Prism.Modularity;
using MESFramework.Module.Production.Views;

namespace MESFramework.Module.Production;

public class ProductionModule : IModule
{
    public void OnInitialized(IContainerProvider containerProvider) { }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<ProductionView, ViewModels.ProductionViewModel>("ProductionView");
    }
}
