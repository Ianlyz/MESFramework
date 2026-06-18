using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;
using log4net;
using log4net.Config;
using System.Reflection;

namespace MESFramework.Infrastructure.Logging;

/// <summary>
/// Log4Net 日志服务实现，文件存储由 LogFileWriter 按分类/日期/小时结构化
/// </summary>
public class Log4NetService : ILogService, IDisposable
{
    private readonly ILog _logger;
    private readonly LogFileWriter _fileWriter;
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
        _fileWriter = new LogFileWriter(AppDomain.CurrentDomain.BaseDirectory);
    }

    public void Debug(string message, string category = LogCategories.System)
    {
        _logger.Debug(message);
        _fileWriter.Write(DateTime.Now, "DEBUG", message, category);
        RaiseLog("DEBUG", message, category);
    }

    public void Info(string message, string category = LogCategories.System)
    {
        _logger.Info(message);
        _fileWriter.Write(DateTime.Now, "INFO", message, category);
        RaiseLog("INFO", message, category);
    }

    public void Warn(string message, string category = LogCategories.System)
    {
        _logger.Warn(message);
        _fileWriter.Write(DateTime.Now, "WARN", message, category);
        RaiseLog("WARN", message, category);
    }

    public void Error(string message, Exception? ex = null, string category = LogCategories.System)
    {
        if (ex != null)
            _logger.Error(message, ex);
        else
            _logger.Error(message);
        _fileWriter.Write(DateTime.Now, "ERROR", message, category);
        RaiseLog("ERROR", message, category);
    }

    public void Fatal(string message, Exception? ex = null, string category = LogCategories.System)
    {
        if (ex != null)
            _logger.Fatal(message, ex);
        else
            _logger.Fatal(message);

        var detailMessage = ex == null
            ? message
            : $"{message}{Environment.NewLine}{ex}";
        _fileWriter.Write(DateTime.Now, "FATAL", detailMessage, category);
        RaiseLog("FATAL", detailMessage, category);
    }

    public string GetLogDirectory(string category = "") => _fileWriter.GetLogDirectory(category);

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

    public void Dispose()
    {
        _fileWriter.Dispose();
    }
}
