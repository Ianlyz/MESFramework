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
            BasicConfigurator.Configure(logRepository);
        }

        _logger = LogManager.GetLogger("MESFramework");
    }

    public void Debug(string message, string category = "System")
    {
        _logger.Debug(message);
        RaiseLog("DEBUG", message, category);
    }

    public void Info(string message, string category = "System")
    {
        _logger.Info(message);
        RaiseLog("INFO", message, category);
    }

    public void Warn(string message, string category = "System")
    {
        _logger.Warn(message);
        RaiseLog("WARN", message, category);
    }

    public void Error(string message, Exception? ex = null, string category = "System")
    {
        if (ex != null)
            _logger.Error(message, ex);
        else
            _logger.Error(message);
        RaiseLog("ERROR", message, category);
    }

    public void Fatal(string message, Exception? ex = null, string category = "System")
    {
        if (ex != null)
            _logger.Fatal(message, ex);
        else
            _logger.Fatal(message);
        RaiseLog("FATAL", message, category);
    }

    private void RaiseLog(string level, string message, string category)
    {
        LogReceived?.Invoke(this, new LogMessageEventArgs
        {
            Timestamp = DateTime.Now,
            Level = level,
            Message = message,
            Category = category
        });
    }
}
