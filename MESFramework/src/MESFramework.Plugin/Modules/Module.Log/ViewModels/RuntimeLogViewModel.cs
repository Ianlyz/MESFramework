using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Prism.Commands;
using Prism.Mvvm;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;
using MESFramework.Module.Log.Views;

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
    public DelegateCommand SetFilterAllCommand { get; }
    public DelegateCommand SetFilterWarnCommand { get; }
    public DelegateCommand SetFilterErrorCommand { get; }
    public DelegateCommand SetFilterFatalCommand { get; }
    public DelegateCommand OpenLogPathCommand { get; }
    public DelegateCommand OpenFullScreenCommand { get; }

    public RuntimeLogViewModel(ILogService logService)
    {
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;

        FilteredEntries = CollectionViewSource.GetDefaultView(LogEntries);

        ClearCommand = new DelegateCommand(() => LogEntries.Clear());
        SetFilterAllCommand = new DelegateCommand(() => ActiveFilter = "All");
        SetFilterWarnCommand = new DelegateCommand(() => ActiveFilter = "Warn");
        SetFilterErrorCommand = new DelegateCommand(() => ActiveFilter = "Error");
        SetFilterFatalCommand = new DelegateCommand(() => ActiveFilter = "Fatal");
        OpenLogPathCommand = new DelegateCommand(() =>
            LogPathLauncher.Open(_logService.GetLogDirectory(LogCategories.Task)));
        OpenFullScreenCommand = new DelegateCommand(OpenFullScreen);

        _logService.LogReceived += OnLogReceived;
        ApplyFilter();
    }

    private void OpenFullScreen()
    {
        var window = new RuntimeLogFullScreenWindow
        {
            DataContext = this
        };
        window.Show();
        window.Activate();
    }

    private void OnLogReceived(object? sender, LogMessageEventArgs e)
    {
        if (e.Level != "FATAL" && e.Category != LogCategories.Task) return;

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
            "Error" => o => ((LogEntryViewModel)o).Level == "ERROR",
            "Fatal" => o => ((LogEntryViewModel)o).Level == "FATAL",
            _ => o => ((LogEntryViewModel)o).Level != "FATAL"
        };
        FilteredEntries.Refresh();
    }
}
