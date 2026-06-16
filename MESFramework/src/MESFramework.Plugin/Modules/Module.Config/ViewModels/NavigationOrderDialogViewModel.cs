using System.Collections.ObjectModel;
using System.Windows;
using MESFramework.Core.Models;

namespace MESFramework.Module.Config.ViewModels;

/// <summary>
/// 导航排序弹窗
/// </summary>
public class NavigationOrderDialogViewModel
{
    public ObservableCollection<OrderItem> Items { get; } = new();
    public Action<string>? OrderChanged { get; set; }

    public NavigationOrderDialogViewModel(ObservableCollection<NavItem> navItems, string[] currentOrder)
    {
        var navDict = navItems.ToDictionary(n => n.ViewName, n => n.DisplayName);
        var ordered = new List<string>();

        foreach (var viewName in currentOrder)
        {
            if (navDict.ContainsKey(viewName))
                ordered.Add(viewName);
        }
        foreach (var nav in navItems)
        {
            if (!ordered.Contains(nav.ViewName))
                ordered.Add(nav.ViewName);
        }

        foreach (var viewName in ordered)
        {
            if (navDict.TryGetValue(viewName, out var displayName))
                Items.Add(new OrderItem(viewName, displayName));
        }
    }

    public void ShowDialog()
    {
        var window = new NavigationOrderWindow(this)
        {
            Owner = Application.Current.MainWindow
        };
        window.ShowDialog();
    }
}

public class OrderItem
{
    public string ViewName { get; }
    public string DisplayName { get; }
    public OrderItem(string viewName, string displayName)
    {
        ViewName = viewName;
        DisplayName = displayName;
    }
}
