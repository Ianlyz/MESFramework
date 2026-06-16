using MESFramework.Core.Interfaces;
using log4net;
using log4net.Config;
using System.Reflection;

namespace MESFramework.Infrastructure.Logging;

/// <summary>
/// Log4Net 日志服务实现
/// </summary>
public class Log4NetService : ILogService
{
    private readonly ILog _logger;
    public event EventHandler<LogMessageEventArgs>? LogReceived;

    public Log4NetService()
    {
        var logRepository = LogManager.GetRepository(Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly());

        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log4net.config");
        if (File.Exists(configPath))
        {
            XmlConfigurator.Configure(logRepository, new FileInfo(configPath));
        }
        else
        {
            // 默认配置：输出到文件和调试窗口
            BasicConfigurator.Configure(logRepository);
        }

        _logger = LogManager.GetLogger("MESFramework");
    }

    public void Debug(string message)
    {
        _logger.Debug(message);
        RaiseLog("DEBUG", message);
    }

    public void Info(string message)
    {
        _logger.Info(message);
        RaiseLog("INFO", message);
    }

    public void Warn(string message)
    {
        _logger.Warn(message);
        RaiseLog("WARN", message);
    }

    public void Error(string message, Exception? ex = null)
    {
        if (ex != null)
            _logger.Error(message, ex);
        else
            _logger.Error(message);
        RaiseLog("ERROR", message);
    }

    public void Fatal(string message, Exception? ex = null)
    {
        if (ex != null)
            _logger.Fatal(message, ex);
        else
            _logger.Fatal(message);
        RaiseLog("FATAL", message);
    }

    private void RaiseLog(string level, string message)
    {
        LogReceived?.Invoke(this, new LogMessageEventArgs
        {
            Timestamp = DateTime.Now,
            Level = level,
            Message = message
        });
    }
}
