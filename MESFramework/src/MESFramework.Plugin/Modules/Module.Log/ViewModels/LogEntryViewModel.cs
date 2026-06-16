using System.Windows.Media;

namespace MESFramework.Module.Log.ViewModels;

public class LogEntryViewModel
{
    public string Timestamp { get; set; } = "";
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";

    public Brush LevelColor => Level switch
    {
        "DEBUG" => new SolidColorBrush(Color.FromRgb(148, 163, 184)),
        "INFO" => new SolidColorBrush(Color.FromRgb(37, 99, 235)),
        "WARN" => new SolidColorBrush(Color.FromRgb(217, 119, 6)),
        "ERROR" => new SolidColorBrush(Color.FromRgb(220, 38, 38)),
        "FATAL" => new SolidColorBrush(Color.FromRgb(220, 38, 38)),
        _ => new SolidColorBrush(Color.FromRgb(100, 116, 139))
    };
}
