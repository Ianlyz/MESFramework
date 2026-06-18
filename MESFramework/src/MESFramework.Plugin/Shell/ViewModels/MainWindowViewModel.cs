using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Regions;
using Prism.Services.Dialogs;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Shell.ViewModels;

public class MainWindowViewModel : BindableBase
{
    private readonly IAuthenticationService _authService;
    private readonly IConfigurationService _configService;
    private readonly ITaskManager _taskManager;
    private readonly IRegionManager _regionManager;
    private readonly IDialogService _dialogService;
    private readonly ILogService _logService;
    private readonly INavigationService _navService;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _statusTimer;
    private readonly Process _currentProcess = Process.GetCurrentProcess();
    private readonly ulong _totalPhysicalMemoryBytes;
    private DateTime _lastStatusSampleTime;
    private TimeSpan _lastTotalProcessorTime;

    private string _deviceName = "MES Framework";
    public string DeviceName { get => _deviceName; set => SetProperty(ref _deviceName, value); }

    private string _currentUser = "\u672a\u767b\u5f55";
    public string CurrentUser { get => _currentUser; set => SetProperty(ref _currentUser, value); }

    private string _currentRole = "-";
    public string CurrentRole { get => _currentRole; set => SetProperty(ref _currentRole, value); }

    private string _currentTime = "";
    public string CurrentTime { get => _currentTime; set => SetProperty(ref _currentTime, value); }

    private string _cpuUsage = "0%";
    public string CpuUsage { get => _cpuUsage; set => SetProperty(ref _cpuUsage, value); }

    private string _memoryUsage = "0%";
    public string MemoryUsage { get => _memoryUsage; set => SetProperty(ref _memoryUsage, value); }

    private bool _isStartEnabled = true;
    public bool IsStartEnabled { get => _isStartEnabled; set => SetProperty(ref _isStartEnabled, value); }

    private bool _isStopEnabled;
    public bool IsStopEnabled { get => _isStopEnabled; set => SetProperty(ref _isStopEnabled, value); }

    public System.Collections.ObjectModel.ObservableCollection<NavItem> NavItems => _navService.Items;

    private NavItem? _selectedNavItem;
    public NavItem? SelectedNavItem
    {
        get => _selectedNavItem;
        set
        {
            if (SetProperty(ref _selectedNavItem, value) && value != null)
            {
                NavigateTo(value.ViewName);
                _navService.SelectedItem = value;
            }
        }
    }

    public DelegateCommand LoginCommand { get; }
    public DelegateCommand ConfigCommand { get; }
    public DelegateCommand VisionCommand { get; }
    public DelegateCommand StartAllCommand { get; }
    public DelegateCommand StopAllCommand { get; }

    public MainWindowViewModel(
        IAuthenticationService authService,
        IConfigurationService configService,
        ITaskManager taskManager,
        IRegionManager regionManager,
        IDialogService dialogService,
        ILogService logService,
        INavigationService navService)
    {
        _authService = authService;
        _configService = configService;
        _taskManager = taskManager;
        _regionManager = regionManager;
        _dialogService = dialogService;
        _logService = logService;
        _navService = navService;
        _dispatcher = Dispatcher.CurrentDispatcher;
        _totalPhysicalMemoryBytes = GetTotalPhysicalMemoryBytes();
        _currentProcess.Refresh();
        _lastTotalProcessorTime = _currentProcess.TotalProcessorTime;
        _lastStatusSampleTime = DateTime.UtcNow;

        LoginCommand = new DelegateCommand(OnLogin);
        ConfigCommand = new DelegateCommand(OnConfig);
        VisionCommand = new DelegateCommand(OnVision);
        StartAllCommand = new DelegateCommand(OnStartAll);
        StopAllCommand = new DelegateCommand(OnStopAll);

        var config = _configService.GetConfig();
        DeviceName = config.DeviceName;

        _authService.UserChanged += (s, e) => DispatchToUi(UpdateUserInfo);
        _taskManager.TaskStateChanged += (s, e) => DispatchToUi(UpdateTaskButtons);

        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _statusTimer.Tick += (s, e) => UpdateStatusBar();
        _statusTimer.Start();

        UpdateUserInfo();
        UpdateTaskButtons();
        _logService.Info("MES Framework \u7cfb\u7edf\u542f\u52a8\u5b8c\u6210");
    }

    /// <summary>
    /// 初始化默认导航（View 加载后调用），用 BeginInvoke 确保 Region 就绪
    /// </summary>
    public void InitializeDefaultView()
    {
        var config = _configService.GetConfig();
        var target = NavItems.FirstOrDefault(n => n.ViewName == config.DefaultViewName);
        var fallback = NavItems.FirstOrDefault();

        _dispatcher.BeginInvoke(new Action(() =>
        {
            SelectedNavItem = target ?? fallback;
        }), DispatcherPriority.Loaded);
    }

    private void OnLogin()
    {
        _dialogService.ShowDialog("LoginDialog", result =>
        {
            if (result.Result == ButtonResult.OK)
            {
                UpdateUserInfo();
                _logService.Info($"User {_authService.CurrentUser?.Username} logged in");
            }
        });
    }

    private void OnConfig() => _dialogService.ShowDialog("ConfigDialog", _ => { });
    private void OnVision() => _dialogService.ShowDialog("VisionDialog", _ => { });

    private async void OnStartAll()
    {
        _logService.Info("Starting all tasks...");
        await _taskManager.StartAllAsync();
        UpdateTaskButtons();
    }

    private async void OnStopAll()
    {
        _logService.Info("Stopping all tasks...");
        await _taskManager.StopAllAsync();
        UpdateTaskButtons();
    }

    public void NavigateTo(string viewName)
    {
        _regionManager.RequestNavigate("MainContentRegion", viewName);
    }

    private void UpdateUserInfo()
    {
        if (_authService.IsLoggedIn && _authService.CurrentUser != null)
        {
            CurrentUser = _authService.CurrentUser.Username;
            CurrentRole = _authService.CurrentUser.Role.ToString();
        }
        else
        {
            CurrentUser = "\u672a\u767b\u5f55";
            CurrentRole = "-";
        }
    }

    private void UpdateTaskButtons()
    {
        IsStartEnabled = _taskManager.CanStart;
        IsStopEnabled = _taskManager.IsRunning;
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

    private void UpdateStatusBar()
    {
        CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        _currentProcess.Refresh();

        var now = DateTime.UtcNow;
        var totalProcessorTime = _currentProcess.TotalProcessorTime;
        var elapsedMilliseconds = (now - _lastStatusSampleTime).TotalMilliseconds;
        var processorMilliseconds = (totalProcessorTime - _lastTotalProcessorTime).TotalMilliseconds;
        var cpuPercent = elapsedMilliseconds > 0
            ? processorMilliseconds / (elapsedMilliseconds * Environment.ProcessorCount) * 100
            : 0;

        var memoryPercent = _totalPhysicalMemoryBytes > 0
            ? _currentProcess.WorkingSet64 / (double)_totalPhysicalMemoryBytes * 100
            : 0;

        CpuUsage = $"{Math.Clamp(cpuPercent, 0, 100):F1}%";
        MemoryUsage = $"{Math.Clamp(memoryPercent, 0, 100):F1}%";

        _lastTotalProcessorTime = totalProcessorTime;
        _lastStatusSampleTime = now;
    }

    private static ulong GetTotalPhysicalMemoryBytes()
    {
        var memoryStatus = new MemoryStatusEx
        {
            Length = (uint)Marshal.SizeOf<MemoryStatusEx>()
        };

        return GlobalMemoryStatusEx(ref memoryStatus)
            ? memoryStatus.TotalPhysicalMemory
            : 0;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx lpBuffer);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysicalMemory;
        public ulong AvailablePhysicalMemory;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }
}
