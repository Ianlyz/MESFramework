using Prism.Mvvm;

namespace MESFramework.Module.Production.ViewModels;

public class ProductionViewModel : BindableBase
{
    private int _totalCount;
    public int TotalCount
    {
        get => _totalCount;
        set => SetProperty(ref _totalCount, value);
    }

    private int _passCount;
    public int PassCount
    {
        get => _passCount;
        set => SetProperty(ref _passCount, value);
    }

    private int _failCount;
    public int FailCount
    {
        get => _failCount;
        set => SetProperty(ref _failCount, value);
    }

    private string _passRate = "0%";
    public string PassRate
    {
        get => _passRate;
        set => SetProperty(ref _passRate, value);
    }

    public ProductionViewModel()
    {
        // 默认值，后续接入真实数据
        TotalCount = 0;
        PassCount = 0;
        FailCount = 0;
        PassRate = "0%";
    }
}
