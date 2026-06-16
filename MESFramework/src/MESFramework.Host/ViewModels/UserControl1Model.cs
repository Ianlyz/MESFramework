using Prism.Mvvm;

namespace MESFramework.Host.ViewModels;

public class UserControl1Model : BindableBase
{
    private string _deviceStatus = "运行中";
    public string DeviceStatus { get => _deviceStatus; set => SetProperty(ref _deviceStatus, value); }

    private string _runTime = "12h 36m";
    public string RunTime { get => _runTime; set => SetProperty(ref _runTime, value); }

    private string _temperature = "36.5°C";
    public string Temperature { get => _temperature; set => SetProperty(ref _temperature, value); }
}
