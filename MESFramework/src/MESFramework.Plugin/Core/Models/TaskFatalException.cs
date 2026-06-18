namespace MESFramework.Core.Models;

public class TaskFatalException : Exception
{
    public string TaskName { get; }

    public TaskFatalException(string taskName, string message, Exception? innerException = null)
        : base(string.IsNullOrWhiteSpace(message) ? $"Task '{taskName}' fatal error." : message, innerException)
    {
        TaskName = taskName;
    }
}
