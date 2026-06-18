using System.Windows;
using System.Windows.Input;

namespace MESFramework.Module.Log.Views;

public partial class RuntimeLogFullScreenWindow : Window
{
    public RuntimeLogFullScreenWindow()
    {
        InitializeComponent();
    }

    private void LogListView_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.C || (Keyboard.Modifiers & ModifierKeys.Control) != ModifierKeys.Control)
            return;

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
