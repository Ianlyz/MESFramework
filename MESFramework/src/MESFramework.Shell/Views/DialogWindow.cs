using System.Windows;
using Prism.Services.Dialogs;

namespace MESFramework.Shell.Views;

/// <summary>
/// Prism 对话框的统一宿主窗口
/// </summary>
public class DialogWindow : Window, IDialogWindow
{
    public DialogWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        MouseLeftButtonDown += (s, e) => DragMove();
    }

    public IDialogResult? Result { get; set; }
}
