using MESFramework.Core.Enums;
using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 认证服务接口
/// </summary>
public interface IAuthenticationService
{
    /// <summary>当前登录用户</summary>
    UserModel? CurrentUser { get; }

    /// <summary>是否已登录</summary>
    bool IsLoggedIn { get; }

    /// <summary>登录</summary>
    bool Login(string username, string password);

    /// <summary>登出</summary>
    void Logout();

    /// <summary>用户状态变化事件</summary>
    event EventHandler? UserChanged;
}
