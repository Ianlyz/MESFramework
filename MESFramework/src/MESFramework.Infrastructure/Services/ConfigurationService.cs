using System.Text.Json;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Infrastructure.Services;

/// <summary>
/// 配置服务实现 - JSON文件持久化
/// </summary>
public class ConfigurationService : IConfigurationService
{
    private readonly string _configPath;
    private SystemConfig? _config;
    private static readonly object _lock = new();

    public event EventHandler? ConfigChanged;

    public ConfigurationService()
    {
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        _configPath = Path.Combine(appDir, "Config", "system.json");
    }

    public SystemConfig GetConfig()
    {
        if (_config != null) return _config;

        lock (_lock)
        {
            if (_config != null) return _config;

            if (File.Exists(_configPath))
            {
                try
                {
                    var json = File.ReadAllText(_configPath);
                    _config = JsonSerializer.Deserialize<SystemConfig>(json) ?? new SystemConfig();
                }
                catch
                {
                    _config = new SystemConfig();
                }
            }
            else
            {
                _config = new SystemConfig();
                SaveConfig(_config);
            }
        }

        return _config;
    }

    public void SaveConfig(SystemConfig config)
    {
        var dir = Path.GetDirectoryName(_configPath)!;
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
        _config = config;
        ConfigChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetToDefault()
    {
        SaveConfig(new SystemConfig());
    }
}
