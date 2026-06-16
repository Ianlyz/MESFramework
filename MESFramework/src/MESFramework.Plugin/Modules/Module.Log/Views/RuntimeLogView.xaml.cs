using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace MESFramework.Module.Log.Views;

public partial class RuntimeLogView : UserControl
{
    public RuntimeLogView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ViewModels.RuntimeLogViewModel oldVm)
            oldVm.LogEntries.CollectionChanged -= OnCollectionChanged;

        if (e.NewValue is ViewModels.RuntimeLogViewModel newVm)
            newVm.LogEntries.CollectionChanged += OnCollectionChanged;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Add)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (LogListView.Items.Count > 0)
                {
                    var border = VisualTreeHelper.GetChild(LogListView, 0) as Decorator;
                    var scrollViewer = border?.Child as ScrollViewer;
                    scrollViewer?.ScrollToEnd();
                }
            }), System.Windows.Threading.DispatcherPriority.Background);
        }
    }

    private void LogListView_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            try
            {
                var selected = LogListView.SelectedItems;
                if (selected.Count > 0)
                {
                    var lines = selected.Cast<ViewModels.LogEntryViewModel>()
                        .Select(entry => $"[{entry.Timestamp}] [{entry.Level}] {entry.Message}");
                    Clipboard.SetText(string.Join(Environment.NewLine, lines));
                }
            }
            catch { }

            e.Handled = true;
        }
    }
}
