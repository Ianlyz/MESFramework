using MESFramework.Core.Enums;

namespace MESFramework.Core.Models;

/// <summary>
/// 用户信息模型
/// </summary>
public class UserModel
{
    public string Username { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Operator;
    public DateTime LoginTime { get; set; }

    public override string ToString() => $"{Username} ({Role})";
}
