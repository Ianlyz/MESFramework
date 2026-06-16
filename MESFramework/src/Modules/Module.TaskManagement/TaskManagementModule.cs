using Prism.Ioc;
using Prism.Modularity;
using MESFramework.Module.TaskManagement.Views;

namespace MESFramework.Module.TaskManagement;

public class TaskManagementModule : IModule
{
    public void OnInitialized(IContainerProvider containerProvider) { }

    public void RegisterTypes(IContainerRegistry containerRegistry)
    {
        containerRegistry.RegisterForNavigation<TaskView, ViewModels.TaskViewModel>("TaskView");
    }
}
