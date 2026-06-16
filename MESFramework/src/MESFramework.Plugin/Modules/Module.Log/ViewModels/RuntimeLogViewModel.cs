using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using Prism.Commands;
using Prism.Mvvm;
using MESFramework.Core.Interfaces;

namespace MESFramework.Module.Log.ViewModels;

public class RuntimeLogViewModel : BindableBase
{
    private readonly ILogService _logService;
    private readonly Dispatcher _dispatcher;
    private const int MaxEntries = 2000;

    public ObservableCollection<LogEntryViewModel> LogEntries { get; } = new();
    public DelegateCommand ClearCommand { get; }

    public RuntimeLogViewModel(ILogService logService)
    {
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;
        ClearCommand = new DelegateCommand(() => LogEntries.Clear());
        _logService.LogReceived += OnLogReceived;
    }

    private void OnLogReceived(object? sender, LogMessageEventArgs e)
    {
        if (e.Category != "Task") return;

        if (_dispatcher.CheckAccess())
            AddEntry(e);
        else
            _dispatcher.Invoke(() => AddEntry(e));
    }

    private void AddEntry(LogMessageEventArgs e)
    {
        LogEntries.Add(new LogEntryViewModel
        {
            Timestamp = e.Timestamp.ToString("HH:mm:ss.fff"),
            Level = e.Level,
            Message = e.Message
        });

        while (LogEntries.Count > MaxEntries)
            LogEntries.RemoveAt(0);
    }
}
