namespace MESFramework.Core.Interfaces;

/// <summary>
/// ??????
/// </summary>
public interface ILogService
{
    void Debug(string message, string category = "System");
    void Info(string message, string category = "System");
    void Warn(string message, string category = "System");
    void Error(string message, Exception? ex = null, string category = "System");
    void Fatal(string message, Exception? ex = null, string category = "System");

    /// <summary>????????????UI????</summary>
    event EventHandler<LogMessageEventArgs>? LogReceived;
}

public class LogMessageEventArgs : EventArgs
{
    public DateTime Timestamp { get; set; }
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";
    public string Category { get; set; } = "System";
}
