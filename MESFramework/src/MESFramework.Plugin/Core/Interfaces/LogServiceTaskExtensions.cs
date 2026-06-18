using MESFramework.Core.Models;

namespace MESFramework.Core.Interfaces;

public static class LogServiceTaskExtensions
{
    public static void TaskDebug(this ILogService logService, string message) =>
        logService.Debug(message, LogCategories.Task);

    public static void TaskInfo(this ILogService logService, string message) =>
        logService.Info(message, LogCategories.Task);

    public static void TaskWarn(this ILogService logService, string message) =>
        logService.Warn(message, LogCategories.Task);

    public static void TaskError(this ILogService logService, string message, Exception? ex = null) =>
        logService.Error(message, ex, LogCategories.Task);

    public static void TaskFatal(this ILogService logService, string message, Exception? ex = null) =>
        logService.Fatal(message, ex, LogCategories.Task);
}
