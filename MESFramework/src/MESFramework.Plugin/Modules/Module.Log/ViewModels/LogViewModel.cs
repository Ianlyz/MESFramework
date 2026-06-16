using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using Prism.Commands;
using Prism.Mvvm;
using MESFramework.Core.Interfaces;

namespace MESFramework.Module.Log.ViewModels;

public class LogViewModel : BindableBase
{
    private readonly ILogService _logService;
    private readonly Dispatcher _dispatcher;
    private const int MaxLogEntries = 5000;

    public ObservableCollection<LogEntryViewModel> LogEntries { get; } = new();

    public DelegateCommand ClearCommand { get; }

    public LogViewModel(ILogService logService)
    {
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;

        ClearCommand = new DelegateCommand(() => LogEntries.Clear());

        _logService.LogReceived += OnLogReceived;
    }

    private void OnLogReceived(object? sender, LogMessageEventArgs e)
    {
        if (_dispatcher.CheckAccess())
        {
            AddLogEntry(e);
        }
        else
        {
            _dispatcher.Invoke(() => AddLogEntry(e));
        }
    }

    private void AddLogEntry(LogMessageEventArgs e)
    {
        LogEntries.Add(new LogEntryViewModel
        {
            Timestamp = e.Timestamp.ToString("HH:mm:ss.fff"),
            Level = e.Level,
            Message = e.Message
        });

        // 限制日志数量
        while (LogEntries.Count > MaxLogEntries)
        {
            LogEntries.RemoveAt(0);
        }
    }
}

public class LogEntryViewModel
{
    public string Timestamp { get; set; } = "";
    public string Level { get; set; } = "";
    public string Message { get; set; } = "";

    public Brush LevelColor => Level switch
    {
        "DEBUG" => new SolidColorBrush(Color.FromRgb(158, 158, 184)),
        "INFO" => new SolidColorBrush(Color.FromRgb(66, 165, 245)),
        "WARN" => new SolidColorBrush(Color.FromRgb(255, 167, 38)),
        "ERROR" => new SolidColorBrush(Color.FromRgb(239, 83, 80)),
        "FATAL" => new SolidColorBrush(Color.FromRgb(239, 83, 80)),
        _ => Brushes.Gray
    };
}
