using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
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
    public ICollectionView FilteredEntries { get; }

    private string _activeFilter = "All";
    public string ActiveFilter
    {
        get => _activeFilter;
        set { SetProperty(ref _activeFilter, value); ApplyFilter(); }
    }

    public DelegateCommand ClearCommand { get; }
    public DelegateCommand CopyCommand { get; }
    public DelegateCommand SetFilterAllCommand { get; }
    public DelegateCommand SetFilterWarnCommand { get; }
    public DelegateCommand SetFilterErrorCommand { get; }

    public RuntimeLogViewModel(ILogService logService)
    {
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;

        FilteredEntries = CollectionViewSource.GetDefaultView(LogEntries);

        ClearCommand = new DelegateCommand(() => LogEntries.Clear());
        CopyCommand = new DelegateCommand(OnCopy);
        SetFilterAllCommand = new DelegateCommand(() => ActiveFilter = "All");
        SetFilterWarnCommand = new DelegateCommand(() => ActiveFilter = "Warn");
        SetFilterErrorCommand = new DelegateCommand(() => ActiveFilter = "Error");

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

    private void ApplyFilter()
    {
        FilteredEntries.Filter = ActiveFilter switch
        {
            "Warn" => o => ((LogEntryViewModel)o).Level == "WARN",
            "Error" => o => ((LogEntryViewModel)o).Level is "ERROR" or "FATAL",
            _ => null
        };
        FilteredEntries.Refresh();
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