using System.Collections.ObjectModel;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using MESFramework.Core.Interfaces;

namespace MESFramework.Module.Login.ViewModels;

public class LoginDialogViewModel : BindableBase, IDialogAware
{
    private readonly IAuthenticationService _authService;

    public string Title => "用户登录";

    public ObservableCollection<string> Users { get; } = new()
    {
        "Operator", "Engineer", "Developer"
    };

    private string _selectedUser = "Operator";
    public string SelectedUser
    {
        get => _selectedUser;
        set => SetProperty(ref _selectedUser, value);
    }

    private string _errorMessage = "";
    public string ErrorMessage
    {
        get => _errorMessage;
        set
        {
            SetProperty(ref _errorMessage, value);
            RaisePropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    public DelegateCommand LoginCommand { get; }
    public DelegateCommand CancelCommand { get; }

    public event Action<IDialogResult>? RequestClose;

    public LoginDialogViewModel(IAuthenticationService authService)
    {
        _authService = authService;
        LoginCommand = new DelegateCommand(DoLogin);
        CancelCommand = new DelegateCommand(DoCancel);
    }

    private void DoLogin()
    {
        // 密码与用户名相同（简化逻辑，实际可扩展为数据库验证）
        if (_authService.Login(SelectedUser, SelectedUser))
        {
            RequestClose?.Invoke(new DialogResult(ButtonResult.OK));
        }
        else
        {
            ErrorMessage = "登录失败，请检查用户名和密码";
        }
    }

    private void DoCancel()
    {
        RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel));
    }

    public bool CanCloseDialog() => true;

    public void OnDialogClosed() { }

    public void OnDialogOpened(IDialogParameters parameters) { }
}
