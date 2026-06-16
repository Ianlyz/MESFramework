namespace MESFramework.Core.Interfaces;

/// <summary>
/// 日志服务接口
/// </summary>
public interface ILogService
{
    void Debug(string message);
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? ex = null);
    void Fatal(string message, Exception? ex = null);

    /// <summary>日志消息事件，用于推送到UI日志面板</summary>
    event EventHandler<LogMessageEventArgs>? LogReceived;
}

public class LogMessageEventArgs : EventArgs
{
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";
}
