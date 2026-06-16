using System.Collections.ObjectModel;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Services;

public class NavigationServiceImpl : INavigationService
{
    public ObservableCollection<NavItem> Items { get; } = new();

    private NavItem? _selectedItem;
    public NavItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            if (_selectedItem != value)
            {
                _selectedItem = value;
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public event EventHandler? SelectionChanged;

    public void AddItem(string displayName, string viewName, string icon = "")
    {
        Items.Add(new NavItem
        {
            DisplayName = displayName,
            ViewName = viewName,
            Icon = icon
        });
    }

    public void SortByOrder(IEnumerable<string> orderedViewNames)
    {
        var orderList = orderedViewNames.ToList();
        if (orderList.Count == 0) return;

        // 构建目标位置映射: ViewName -> 目标 index
        var targetIndex = new Dictionary<string, int>();
        for (int i = 0; i < orderList.Count; i++)
            targetIndex[orderList[i]] = i;

        int maxKnown = orderList.Count;
        // 未在排序中的项放到后面
        for (int i = 0; i < Items.Count; i++)
        {
            if (!targetIndex.ContainsKey(Items[i].ViewName))
            {
                targetIndex[Items[i].ViewName] = maxKnown++;
            }
        }

        // 冒泡排序：用 Move 交换位置
        for (int i = 0; i < Items.Count - 1; i++)
        {
            for (int j = 0; j < Items.Count - 1 - i; j++)
            {
                var nameA = Items[j].ViewName;
                var nameB = Items[j + 1].ViewName;
                int idxA = targetIndex.TryGetValue(nameA, out var ia) ? ia : int.MaxValue;
                int idxB = targetIndex.TryGetValue(nameB, out var ib) ? ib : int.MaxValue;

                if (idxA > idxB)
                {
                    Items.Move(j + 1, j);
                }
            }
        }
    }
}
