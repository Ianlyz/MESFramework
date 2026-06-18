namespace MESFramework.Core.Models;

public class TaskErrorException : Exception
{
    public string TaskName { get; }

    public TaskErrorException(string taskName, string message)
        : base(string.IsNullOrWhiteSpace(message) ? $"Task '{taskName}' error." : message)
    {
        TaskName = taskName;
    }
}
