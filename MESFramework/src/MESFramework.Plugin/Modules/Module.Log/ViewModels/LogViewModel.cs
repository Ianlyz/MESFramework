using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Prism.Commands;
using Prism.Mvvm;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Module.Log.ViewModels;

public class LogViewModel : BindableBase
{
    private readonly ILogService _logService;
    private readonly Dispatcher _dispatcher;
    private const int MaxLogEntries = 5000;

    public ObservableCollection<LogEntryViewModel> LogEntries { get; } = new();
    public ICollectionView FilteredEntries { get; }
    public DelegateCommand OpenLogPathCommand { get; }

    public LogViewModel(ILogService logService)
    {
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;
        FilteredEntries = CollectionViewSource.GetDefaultView(LogEntries);
        OpenLogPathCommand = new DelegateCommand(() =>
            LogPathLauncher.Open(_logService.GetLogDirectory(LogCategories.System)));
        _logService.LogReceived += OnLogReceived;
    }

    private void OnLogReceived(object? sender, LogMessageEventArgs e)
    {
        if (e.Category != LogCategories.System) return;
        if (e.Level == "FATAL") return;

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
}
