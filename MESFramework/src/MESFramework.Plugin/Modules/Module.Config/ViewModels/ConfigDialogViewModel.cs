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
    private readonly INavigationService _navService;
    private SystemConfig _config = null!;

    public string Title => "\u7cfb\u7edf\u914d\u7f6e";
    public string CurrentUserRole => _authService.CurrentUser?.Role.ToString() ?? "\u672a\u767b\u5f55";
    public bool CanEdit => _authService.CurrentUser?.Role > UserRole.Operator;

    public ObservableCollection<ConfigGroupViewModel> ConfigGroups { get; } = new();

    public DelegateCommand SaveCommand { get; }
    public DelegateCommand ResetCommand { get; }
    public DelegateCommand CloseCommand { get; }

    public event Action<IDialogResult>? RequestClose;

    public ConfigDialogViewModel(
        IAuthenticationService authService,
        IConfigurationService configService,
        INavigationService navService)
    {
        _authService = authService;
        _configService = configService;
        _navService = navService;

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
                var item = CreateConfigItem(attr, prop, value);
                group.Items.Add(item);
            }
            ConfigGroups.Add(group);
        }
        RefreshConfigItems();
    }

    private ConfigItemViewModel CreateConfigItem(ConfigItemAttribute attr, PropertyInfo prop, object? value)
    {
        var item = new ConfigItemViewModel(
            attr.DisplayName, prop.Name, prop.PropertyType, value,
            attr.Permission, attr.IsSystemParameter, attr.Description, attr.ControlType);

        // 值变化时写回 config 对象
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

        // ComboBox: 用导航项填充下拉列表
        if (attr.ControlType == ConfigControlType.ComboBox)
        {
            foreach (var nav in _navService.Items)
                item.ComboBoxItems.Add(new ComboBoxOption(nav.ViewName, nav.DisplayName));
            item.SelectedComboBoxKey = value?.ToString() ?? "";
            item.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ConfigItemViewModel.SelectedComboBoxKey))
                    item.Value = item.SelectedComboBoxKey;
            };
        }

        // NavigationOrder: 打开排序弹窗
        if (attr.ControlType == ConfigControlType.NavigationOrder)
        {
            item.OpenOrderCommand = new DelegateCommand(() =>
            {
                var currentOrder = (value?.ToString() ?? "")
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var dialog = new NavigationOrderDialogViewModel(_navService.Items, currentOrder);
                dialog.OrderChanged += (newOrder) =>
                {
                    item.Value = newOrder;
                    prop.SetValue(_config, newOrder);
                };
                dialog.ShowDialog();
            });
        }

        return item;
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
        MessageBox.Show("\u914d\u7f6e\u5df2\u4fdd\u5b58", "\u63d0\u793a", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnReset()
    {
        var result = MessageBox.Show("\u786e\u5b9a\u8981\u91cd\u7f6e\u6240\u6709\u914d\u7f6e\u4e3a\u9ed8\u8ba4\u503c\u5417\uff1f", "\u786e\u8ba4", MessageBoxButton.YesNo, MessageBoxImage.Question);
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

/// <summary>下拉选项</summary>
public class ComboBoxOption
{
    public string Key { get; }
    public string Display { get; }
    public ComboBoxOption(string key, string display) { Key = key; Display = display; }
    public override string ToString() => Display;
}

/// <summary>
/// 单个配置项
/// </summary>
public class ConfigItemViewModel : BindableBase
{
    private readonly ConfigPermission _permission;
    private readonly bool _isSystemParameter;

    public string DisplayName { get; }
    public string PropertyName { get; }
    public Type ValueType { get; }
    public string Description { get; }
    public ConfigControlType ControlType { get; }

    // 类型判断
    public bool IsStringType => ControlType == ConfigControlType.Auto && ValueType == typeof(string);
    public bool IsNumericType => ControlType == ConfigControlType.Auto && (ValueType == typeof(int) || ValueType == typeof(double) || ValueType == typeof(float));
    public bool IsBoolType => ControlType == ConfigControlType.Auto && ValueType == typeof(bool);
    public bool IsComboBoxType => ControlType == ConfigControlType.ComboBox;
    public bool IsNavigationOrderType => ControlType == ConfigControlType.NavigationOrder;

    // ComboBox 数据
    public ObservableCollection<ComboBoxOption> ComboBoxItems { get; } = new();

    private string _selectedComboBoxKey = "";
    public string SelectedComboBoxKey
    {
        get => _selectedComboBoxKey;
        set => SetProperty(ref _selectedComboBoxKey, value);
    }

    // NavigationOrder 命令
    public DelegateCommand? OpenOrderCommand { get; set; }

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

    public string StringValue
    {
        get => _value?.ToString() ?? "0";
        set { SetProperty(ref _value, value); RaisePropertyChanged(nameof(Value)); ValueChanged?.Invoke(this, EventArgs.Empty); }
    }

    public bool BoolValue
    {
        get => _value is bool b && b;
        set { SetProperty(ref _value, value); RaisePropertyChanged(nameof(Value)); ValueChanged?.Invoke(this, EventArgs.Empty); }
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
        ConfigPermission permission, bool isSystemParameter, string description, ConfigControlType controlType = ConfigControlType.Auto)
    {
        DisplayName = displayName;
        PropertyName = propertyName;
        ValueType = valueType;
        Value = value;
        _permission = permission;
        _isSystemParameter = isSystemParameter;
        Description = description;
        ControlType = controlType;
    }

    public void UpdateEditability(UserRole userRole)
    {
        if (userRole == UserRole.Developer) IsEditable = true;
        else if (userRole == UserRole.Engineer) IsEditable = !_isSystemParameter && _permission <= ConfigPermission.Engineer;
        else IsEditable = false;
    }
}
