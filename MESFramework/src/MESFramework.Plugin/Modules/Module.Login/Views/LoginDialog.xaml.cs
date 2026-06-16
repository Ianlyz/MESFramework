using System.Windows.Controls;

namespace MESFramework.Module.Login.Views;

public partial class LoginDialog : UserControl
{
    public LoginDialog()
    {
        InitializeComponent();
    }

    public string Password => PasswordBox.Password;
}
