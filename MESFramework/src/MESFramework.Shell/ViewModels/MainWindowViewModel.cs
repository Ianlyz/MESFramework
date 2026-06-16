using System.Diagnostics;
using System.Windows.Threading;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Regions;
using Prism.Services.Dialogs;
using MESFramework.Core.Interfaces;

namespace MESFramework.Shell.ViewModels;

public class MainWindowViewModel : BindableBase
{
    private readonly IAuthenticationService _authService;
    private readonly IConfigurationService _configService;
    private readonly ITaskManager _taskManager;
    private readonly IRegionManager _regionManager;
    private readonly IDialogService _dialogService;
    private readonly ILogService _logService;
    private readonly DispatcherTimer _statusTimer;
    private readonly Dispatcher _dispatcher;
    private readonly Process _currentProcess = Process.GetCurrentProcess();

    private string _deviceName = "MES Framework";
    public string DeviceName
    {
        get => _deviceName;
        set => SetProperty(ref _deviceName, value);
    }

    private string _currentUser = "未登录";
    public string CurrentUser
    {
        get => _currentUser;
        set => SetProperty(ref _currentUser, value);
    }

    private string _currentRole = "-";
    public string CurrentRole
    {
        get => _currentRole;
        set => SetProperty(ref _currentRole, value);
    }

    private string _currentTime = "";
    public string CurrentTime
    {
        get => _currentTime;
        set => SetProperty(ref _currentTime, value);
    }

    private string _cpuUsage = "0%";
    public string CpuUsage
    {
        get => _cpuUsage;
        set => SetProperty(ref _cpuUsage, value);
    }

    private string _memoryUsage = "0 MB";
    public string MemoryUsage
    {
        get => _memoryUsage;
        set => SetProperty(ref _memoryUsage, value);
    }

    private bool _isStartEnabled = true;
    public bool IsStartEnabled
    {
        get => _isStartEnabled;
        set => SetProperty(ref _isStartEnabled, value);
    }

    private bool _isStopEnabled;
    public bool IsStopEnabled
    {
        get => _isStopEnabled;
        set => SetProperty(ref _isStopEnabled, value);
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
        ILogService logService)
    {
        _authService = authService;
        _configService = configService;
        _taskManager = taskManager;
        _regionManager = regionManager;
        _dialogService = dialogService;
        _logService = logService;
        _dispatcher = Dispatcher.CurrentDispatcher;

        LoginCommand = new DelegateCommand(OnLogin);
        ConfigCommand = new DelegateCommand(OnConfig);
        VisionCommand = new DelegateCommand(OnVision);
        StartAllCommand = new DelegateCommand(OnStartAll);
        StopAllCommand = new DelegateCommand(OnStopAll);

        var config = _configService.GetConfig();
        DeviceName = config.DeviceName;

        _authService.UserChanged += (s, e) => _dispatcher.Invoke(UpdateUserInfo);

        _taskManager.TaskStateChanged += (s, e) => _dispatcher.Invoke(UpdateTaskButtons);

        _statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _statusTimer.Tick += (s, e) => UpdateStatusBar();
        _statusTimer.Start();

        UpdateUserInfo();
        UpdateTaskButtons();

        _logService.Info("MES Framework 系统启动完成");
    }

    public void InitializeDefaultView()
    {
        NavigateTo("VisionView");
    }

    private void OnLogin()
    {
        _dialogService.ShowDialog("LoginDialog", result =>
        {
            if (result.Result == ButtonResult.OK)
            {
                UpdateUserInfo();
                _logService.Info($"用户 {_authService.CurrentUser?.Username} 登录成功");
            }
        });
    }

    private void OnConfig()
    {
        _dialogService.ShowDialog("ConfigDialog", result => { });
    }

    private void OnVision()
    {
        _dialogService.ShowDialog("VisionDialog", result => { });
    }

    private async void OnStartAll()
    {
        _logService.Info("启动所有任务...");
        await _taskManager.StartAllAsync();
        UpdateTaskButtons();
    }

    private async void OnStopAll()
    {
        _logService.Info("停止所有任务...");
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
            CurrentUser = "未登录";
            CurrentRole = "-";
        }
    }

    private void UpdateTaskButtons()
    {
        IsStartEnabled = !_taskManager.IsRunning;
        IsStopEnabled = _taskManager.IsRunning;
    }

    private void UpdateStatusBar()
    {
        CurrentTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        _currentProcess.Refresh();
        var memMB = _currentProcess.WorkingSet64 / 1024.0 / 1024.0;
        MemoryUsage = $"{memMB:F1} MB";

        CpuUsage = $"{Environment.ProcessorCount} cores";
    }
}
