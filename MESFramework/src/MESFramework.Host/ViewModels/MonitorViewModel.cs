using System.Windows.Media;
using System.Windows.Threading;
using MESFramework.Core.Interfaces;
using Prism.Mvvm;

namespace MESFramework.Host.ViewModels;

public class MonitorViewModel : BindableBase
{
    private readonly ITaskManager _taskManager;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private DateTime? _runStartedAt;

    private string _deviceStatus = "初始化中";
    public string DeviceStatus { get => _deviceStatus; set => SetProperty(ref _deviceStatus, value); }

    private Brush _deviceStatusBrush = Brushes.Gray;
    public Brush DeviceStatusBrush { get => _deviceStatusBrush; set => SetProperty(ref _deviceStatusBrush, value); }

    private string _runTime = "00:00:00";
    public string RunTime { get => _runTime; set => SetProperty(ref _runTime, value); }

    private string _temperature = "36.5°C";
    public string Temperature { get => _temperature; set => SetProperty(ref _temperature, value); }

    public MonitorViewModel(ITaskManager taskManager)
    {
        _taskManager = taskManager;
        _dispatcher = Dispatcher.CurrentDispatcher;

        _taskManager.TaskStateChanged += (_, _) => DispatchToUi(UpdateStatus);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => UpdateStatus();
        _timer.Start();

        UpdateStatus();
    }

    private void UpdateStatus()
    {
        if (_taskManager.IsInitializing)
        {
            DeviceStatus = "初始化中";
            DeviceStatusBrush = Brushes.SlateGray;
            return;
        }

        if (_taskManager.IsInitializationFailed)
        {
            DeviceStatus = "初始化失败";
            DeviceStatusBrush = Brushes.Firebrick;
            return;
        }

        if (_taskManager.IsFatalError)
        {
            DeviceStatus = "致命错误";
            DeviceStatusBrush = Brushes.Firebrick;
            return;
        }

        if (!_taskManager.IsInitialized)
        {
            DeviceStatus = "等待初始化";
            DeviceStatusBrush = Brushes.SlateGray;
            return;
        }

        if (_taskManager.IsError)
        {
            DeviceStatus = "错误";
            DeviceStatusBrush = Brushes.Firebrick;
            return;
        }

        if (_taskManager.IsRunning)
        {
            _runStartedAt ??= DateTime.Now;
            DeviceStatus = "运行中";
            DeviceStatusBrush = Brushes.ForestGreen;
            RunTime = (DateTime.Now - _runStartedAt.Value).ToString(@"hh\:mm\:ss");
            return;
        }

        if (_taskManager.IsCompleted)
        {
            DeviceStatus = "已完成";
            DeviceStatusBrush = new SolidColorBrush(Color.FromRgb(244, 114, 182));
            return;
        }

        DeviceStatus = _runStartedAt.HasValue ? "已停止" : "就绪";
        DeviceStatusBrush = _runStartedAt.HasValue ? Brushes.SlateGray : Brushes.ForestGreen;
    }

    private void DispatchToUi(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
            return;
        }

        _dispatcher.BeginInvoke(action, DispatcherPriority.Background);
    }
}
