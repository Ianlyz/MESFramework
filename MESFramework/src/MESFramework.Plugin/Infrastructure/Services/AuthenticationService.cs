using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Services;

/// <summary>
/// 认证服务实现 - 预置三个用户角色
/// </summary>
public class AuthenticationService : IAuthenticationService
{
    // 预置用户账号
    private readonly Dictionary<string, (string Password, UserRole Role)> _users = new()
    {
        ["Operator"]  = ("Operator",  UserRole.Operator),
        ["Engineer"]  = ("Engineer",  UserRole.Engineer),
        ["Developer"] = ("Developer", UserRole.Developer)
    };

    public UserModel? CurrentUser { get; private set; }
    public bool IsLoggedIn => CurrentUser != null;
    public event EventHandler? UserChanged;

    public bool Login(string username, string password)
    {
        if (_users.TryGetValue(username, out var user) && user.Password == password)
        {
            CurrentUser = new UserModel
            {
                Username = username,
                Role = user.Role,
                LoginTime = DateTime.Now
            };
            UserChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        return false;
    }

    public void Logout()
    {
        CurrentUser = null;
        UserChanged?.Invoke(this, EventArgs.Empty);
    }
}
