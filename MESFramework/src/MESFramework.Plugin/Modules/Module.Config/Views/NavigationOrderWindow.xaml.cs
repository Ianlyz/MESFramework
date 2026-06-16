using System.Windows;

namespace MESFramework.Module.Config.ViewModels;

public partial class NavigationOrderWindow : Window
{
    private readonly NavigationOrderDialogViewModel _vm;

    public NavigationOrderWindow(NavigationOrderDialogViewModel vm)
    {
        InitializeComponent();
        _vm = vm;
        DataContext = vm;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (OrderListBox.Items.Count > 0)
            OrderListBox.SelectedIndex = 0;
    }

    private void BtnUp_Click(object sender, RoutedEventArgs e)
    {
        var idx = OrderListBox.SelectedIndex;
        if (idx > 0)
        {
            _vm.Items.Move(idx, idx - 1);
            OrderListBox.SelectedIndex = idx - 1;
        }
    }

    private void BtnDown_Click(object sender, RoutedEventArgs e)
    {
        var idx = OrderListBox.SelectedIndex;
        if (idx >= 0 && idx < _vm.Items.Count - 1)
        {
            _vm.Items.Move(idx, idx + 1);
            OrderListBox.SelectedIndex = idx + 1;
        }
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        var newOrder = string.Join(",", _vm.Items.Select(i => i.ViewName));
        _vm.OrderChanged?.Invoke(newOrder);
        DialogResult = true;
        Close();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
