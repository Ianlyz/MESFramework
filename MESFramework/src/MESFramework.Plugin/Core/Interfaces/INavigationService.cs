using System.Collections.ObjectModel;
using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 导航服务 - 管理左侧导航栏项目
/// </summary>
public interface INavigationService
{
    /// <summary>所有导航项（UI 绑定）</summary>
    ObservableCollection<NavItem> Items { get; }

    /// <summary>当前选中的导航项</summary>
    NavItem? SelectedItem { get; set; }

    /// <summary>添加导航项</summary>
    void AddItem(string displayName, string viewName, string icon = "");

    /// <summary>
    /// 按指定的 ViewName 顺序重排导航项
    /// 未在 order 中出现的项追加到末尾
    /// </summary>
    void SortByOrder(IEnumerable<string> orderedViewNames);

    /// <summary>选中项变化事件</summary>
    event EventHandler? SelectionChanged;
}
