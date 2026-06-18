namespace MESFramework.Core.Interfaces;

using MESFramework.Core.Models;

/// <summary>
/// ??????
/// </summary>
public interface ILogService
{
    void Debug(string message, string category = LogCategories.System);
    void Info(string message, string category = LogCategories.System);
    void Warn(string message, string category = LogCategories.System);
    void Error(string message, Exception? ex = null, string category = LogCategories.System);
    void Fatal(string message, Exception? ex = null, string category = LogCategories.System);

    string GetLogDirectory(string category = "");

    /// <summary>????????????UI????</summary>
    event EventHandler<LogMessageEventArgs>? LogReceived;
}

public class LogMessageEventArgs : EventArgs
{
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";
    public string Category { get; set; } = LogCategories.System;
}
