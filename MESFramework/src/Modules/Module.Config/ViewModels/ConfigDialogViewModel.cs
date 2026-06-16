using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using MESFramework.Core.Attributes;
using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;

namespace MESFramework.Module.Config.ViewModels;

public class ConfigDialogViewModel : BindableBase, IDialogAware
{
    private readonly IAuthenticationService _authService;
    private readonly IConfigurationService _configService;
    private SystemConfig _config = null!;

    public string Title => "系统配置";
    public string CurrentUserRole => _authService.CurrentUser?.Role.ToString() ?? "未登录";
    public bool CanEdit => _authService.CurrentUser?.Role > UserRole.Operator;

    public ObservableCollection<ConfigGroupViewModel> ConfigGroups { get; } = new();

    public DelegateCommand SaveCommand { get; }
    public DelegateCommand ResetCommand { get; }
    public DelegateCommand CloseCommand { get; }

    public event Action<IDialogResult>? RequestClose;

    public ConfigDialogViewModel(IAuthenticationService authService, IConfigurationService configService)
    {
        _authService = authService;
        _configService = configService;

        SaveCommand = new DelegateCommand(OnSave);
        ResetCommand = new DelegateCommand(OnReset);
        CloseCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));

        _authService.UserChanged += (s, e) =>
        {
            RaisePropertyChanged(nameof(CurrentUserRole));
            RaisePropertyChanged(nameof(CanEdit));
            RefreshConfigItems();
        };
    }

    public bool CanCloseDialog() => true;
    public void OnDialogClosed() { }

    public void OnDialogOpened(IDialogParameters parameters)
    {
        _config = _configService.GetConfig();
        BuildConfigUI();
    }

    private void BuildConfigUI()
    {
        ConfigGroups.Clear();
        var props = typeof(SystemConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var grouped = new Dictionary<string, List<PropertyInfo>>();

        foreach (var prop in props)
        {
            var attr = prop.GetCustomAttribute<ConfigItemAttribute>();
            if (attr == null) continue;
            if (!grouped.ContainsKey(attr.Group))
                grouped[attr.Group] = new List<PropertyInfo>();
            grouped[attr.Group].Add(prop);
        }

        foreach (var (groupName, properties) in grouped)
        {
            var group = new ConfigGroupViewModel { GroupName = groupName };
            foreach (var prop in properties.OrderBy(p => p.GetCustomAttribute<ConfigItemAttribute>()!.Order))
            {
                var attr = prop.GetCustomAttribute<ConfigItemAttribute>()!;
                var value = prop.GetValue(_config);
                var item = new ConfigItemViewModel(attr.DisplayName, prop.Name, prop.PropertyType, value, attr.Permission, attr.IsSystemParameter, attr.Description);
                item.ValueChanged += (s, e) =>
                {
                    try
                    {
                        var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
                        if (targetType == typeof(bool) && item.Value is bool bVal)
                            prop.SetValue(_config, bVal);
                        else if (targetType == typeof(int) && int.TryParse(item.Value?.ToString(), out var iVal))
                            prop.SetValue(_config, iVal);
                        else if (targetType == typeof(double) && double.TryParse(item.Value?.ToString(), out var dVal))
                            prop.SetValue(_config, dVal);
                        else if (item.Value != null)
                            prop.SetValue(_config, Convert.ChangeType(item.Value, targetType));
                    }
                    catch { }
                };
                group.Items.Add(item);
            }
            ConfigGroups.Add(group);
        }
        RefreshConfigItems();
    }

    private void RefreshConfigItems()
    {
        var userRole = _authService.CurrentUser?.Role ?? UserRole.Operator;
        foreach (var group in ConfigGroups)
            foreach (var item in group.Items)
                item.UpdateEditability(userRole);
    }

    private void OnSave()
    {
        _configService.SaveConfig(_config);
        MessageBox.Show("配置已保存", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnReset()
    {
        var result = MessageBox.Show("确定要重置所有配置为默认值吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            _configService.ResetToDefault();
            _config = _configService.GetConfig();
            BuildConfigUI();
        }
    }
}

public class ConfigGroupViewModel
{
    public string GroupName { get; set; } = "";
    public ObservableCollection<ConfigItemViewModel> Items { get; } = new();
}

/// <summary>
/// 单个配置项 - 根据属性类型自动选择编辑控件
/// </summary>
public class ConfigItemViewModel : BindableBase
{
    private readonly ConfigPermission _permission;
    private readonly bool _isSystemParameter;

    public string DisplayName { get; }
    public string PropertyName { get; }
    public Type ValueType { get; }
    public string Description { get; }

    // 类型判断属性，用于DataTemplate选择
    public bool IsStringType => ValueType == typeof(string);
    public bool IsNumericType => ValueType == typeof(int) || ValueType == typeof(double) || ValueType == typeof(float);
    public bool IsBoolType => ValueType == typeof(bool);

    private object? _value;
    public object? Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, value))
            {
                RaisePropertyChanged(nameof(StringValue));
                RaisePropertyChanged(nameof(BoolValue));
                ValueChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    // 为 TextBox 绑定 int/double 值提供字符串代理
    public string StringValue
    {
        get => _value?.ToString() ?? "0";
        set
        {
            SetProperty(ref _value, value);
            RaisePropertyChanged(nameof(Value));
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    // 为 CheckBox 绑定 bool 值
    public bool BoolValue
    {
        get => _value is bool b && b;
        set
        {
            SetProperty(ref _value, value);
            RaisePropertyChanged(nameof(Value));
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool _isEditable;
    public bool IsEditable
    {
        get => _isEditable;
        set => SetProperty(ref _isEditable, value);
    }

    public string PermissionLabel => _permission switch
    {
        ConfigPermission.Developer => "Dev",
        ConfigPermission.Engineer => "Eng",
        _ => ""
    };

    public event EventHandler? ValueChanged;

    public ConfigItemViewModel(string displayName, string propertyName, Type valueType, object? value,
        ConfigPermission permission, bool isSystemParameter, string description)
    {
        DisplayName = displayName;
        PropertyName = propertyName;
        ValueType = valueType;
        Value = value;
        _permission = permission;
        _isSystemParameter = isSystemParameter;
        Description = description;
    }

    public void UpdateEditability(UserRole userRole)
    {
        if (userRole == UserRole.Developer)
            IsEditable = true;
        else if (userRole == UserRole.Engineer)
            IsEditable = !_isSystemParameter && _permission <= ConfigPermission.Engineer;
        else
            IsEditable = false;
    }
}
