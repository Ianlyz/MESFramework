using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// 配置服务接口
/// </summary>
public interface IConfigurationService
{
    /// <summary>获取系统配置</summary>
    SystemConfig GetConfig();

    /// <summary>保存系统配置</summary>
    void SaveConfig(SystemConfig config);

    /// <summary>重置为默认配置</summary>
    void ResetToDefault();

    /// <summary>配置变化事件</summary>
    event EventHandler? ConfigChanged;
}
