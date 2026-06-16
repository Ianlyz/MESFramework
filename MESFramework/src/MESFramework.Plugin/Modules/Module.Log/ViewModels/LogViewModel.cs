using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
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
    public ICollectionView FilteredEntries { get; }

    public DelegateCommand CopyCommand { get; }

    public LogViewModel(ILogService logService)
    {
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;
        FilteredEntries = CollectionViewSource.GetDefaultView(LogEntries);
        CopyCommand = new DelegateCommand(OnCopy);
        _logService.LogReceived += OnLogReceived;
    }

    private void OnLogReceived(object? sender, LogMessageEventArgs e)
    {
        if (e.Category != "System") return;

        if (_dispatcher.CheckAccess())
            AddLogEntry(e);
        else
            _dispatcher.Invoke(() => AddLogEntry(e));
    }

    private void AddLogEntry(LogMessageEventArgs e)
    {
        LogEntries.Add(new LogEntryViewModel
        {
            Timestamp = e.Timestamp.ToString("HH:mm:ss.fff"),
            Level = e.Level,
            Message = e.Message
        });

        while (LogEntries.Count > MaxLogEntries)
            LogEntries.RemoveAt(0);
    }

    private void OnCopy()
    {
        try
        {
            var snapshot = FilteredEntries.Cast<LogEntryViewModel>().ToList();
            var lines = snapshot.Select(e => $"[{e.Timestamp}] [{e.Level}] {e.Message}").ToList();
            if (lines.Count > 0)
                System.Windows.Clipboard.SetText(string.Join(Environment.NewLine, lines));
        }
        catch { }
    }
}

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