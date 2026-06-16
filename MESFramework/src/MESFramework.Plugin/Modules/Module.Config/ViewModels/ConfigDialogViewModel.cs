using System.Collections.ObjectModel;
using System.Reflection;
using System.Text.Json;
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
    private readonly ILogService _logService;
    private readonly IEnumerable<ConfigSectionBase> _configSections;
    private SystemConfig _original = null!;
    private SystemConfig _config = null!;
    private string _configBefore = "";
    private Dictionary<string, string> _propDisplayNames = new();

    public string Title => "配置页面";
    public string CurrentUserRole => _authService.CurrentUser?.Role.ToString() ?? "未登录";
    public bool CanEdit => _authService.CurrentUser?.Role > UserRole.Operator;

    public ObservableCollection<ConfigTabViewModel> Tabs { get; } = new();

    private ConfigTabViewModel? _selectedTab;
    public ConfigTabViewModel? SelectedTab
    {
        get => _selectedTab;
        set => SetProperty(ref _selectedTab, value);
    }

    public DelegateCommand SaveCommand { get; }
    public DelegateCommand CloseCommand { get; }

    public event Action<IDialogResult>? RequestClose;

    public ConfigDialogViewModel(
        IAuthenticationService authService,
        IConfigurationService configService,
        INavigationService navService,
        ILogService logService,
        IEnumerable<ConfigSectionBase> configSections)
    {
        _authService = authService;
        _configService = configService;
        _navService = navService;
        _logService = logService;
        _configSections = configSections;

        SaveCommand = new DelegateCommand(OnSave);
        CloseCommand = new DelegateCommand(OnClose);

        _authService.UserChanged += (s, e) =>
        {
            RaisePropertyChanged(nameof(CurrentUserRole));
            RaisePropertyChanged(nameof(CanEdit));
            RefreshEditability();
        };
    }

    public bool CanCloseDialog() => true;
    public void OnDialogClosed() { }

    public void OnDialogOpened(IDialogParameters parameters)
    {
        _original = _configService.GetConfig();
        _config = CloneConfig(_original);
        _configBefore = JsonSerializer.Serialize(_original);
        BuildDisplayNameMap();
        BuildTabs();
        SelectedTab = Tabs.FirstOrDefault();
    }

    private static SystemConfig CloneConfig(SystemConfig source)
    {
        var json = JsonSerializer.Serialize(source);
        return JsonSerializer.Deserialize<SystemConfig>(json) ?? new SystemConfig();
    }

    private void BuildDisplayNameMap()
    {
        _propDisplayNames.Clear();
        foreach (var prop in typeof(SystemConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var attr = prop.GetCustomAttribute<ConfigItemAttribute>();
            if (attr != null)
                _propDisplayNames[prop.Name] = attr.DisplayName;
        }
    }

    private static readonly string[] TabOrder =
    {
        "通用设置", "基本设置", "通信设置",
        "采集设置", "系统设置", "视觉设置"
    };

    // ??????????????????
    private static readonly HashSet<string> NonExtensibleTabs = new()
    {
        "基本设置", "系统设置"
    };

    private void BuildTabs()
    {
        Tabs.Clear();

        var props = typeof(SystemConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var groupedProps = new Dictionary<string, List<PropertyInfo>>();
        foreach (var prop in props)
        {
            var attr = prop.GetCustomAttribute<ConfigItemAttribute>();
            if (attr == null) continue;
            if (!groupedProps.ContainsKey(attr.Group))
                groupedProps[attr.Group] = new();
            groupedProps[attr.Group].Add(prop);
        }

        // ?????? ConfigSectionBase ????????????? tab?
        var sectionMap = new Dictionary<string, ConfigSectionBase>();
        foreach (var section in _configSections)
        {
            if (!NonExtensibleTabs.Contains(section.SectionName))
                sectionMap[section.SectionName] = section;
        }

        foreach (var tabName in TabOrder)
        {
            var tab = new ConfigTabViewModel { TabName = tabName };

            // 1) SystemConfig ??
            if (groupedProps.TryGetValue(tabName, out var tabProps))
            {
                foreach (var prop in tabProps.OrderBy(p => p.GetCustomAttribute<ConfigItemAttribute>()!.Order))
                {
                    var attr = prop.GetCustomAttribute<ConfigItemAttribute>()!;
                    var value = prop.GetValue(_config);
                    var item = CreateConfigItem(attr, prop, value);
                    tab.Items.Add(item);
                }
            }

            // 2) ?? ConfigSectionBase ???????? tab?
            if (sectionMap.TryGetValue(tabName, out var section))
            {
                foreach (var sectionItem in section.GetItems())
                {
                    tab.Items.Add(new ConfigItemViewModel(
                        sectionItem.DisplayName, sectionItem.Key, typeof(string),
                        sectionItem.Value, ConfigPermission.Engineer, false, sectionItem.Description));
                }
            }

            // 3) CustomSettings ???????
            if (_config.CustomSettings.TryGetValue(tabName, out var customDict))
            {
                foreach (var kvp in customDict)
                {
                    tab.Items.Add(new ConfigItemViewModel(
                        kvp.Key, kvp.Key, typeof(string),
                        kvp.Value, ConfigPermission.Engineer, false, ""));
                }
            }

            Tabs.Add(tab);
        }

        RefreshEditability();
    }

    private ConfigItemViewModel CreateConfigItem(ConfigItemAttribute attr, PropertyInfo prop, object? value)
    {
        var item = new ConfigItemViewModel(
            attr.DisplayName, prop.Name, prop.PropertyType, value,
            attr.Permission, attr.IsSystemParameter, attr.Description, attr.ControlType);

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

    private void RefreshEditability()
    {
        var userRole = _authService.CurrentUser?.Role ?? UserRole.Operator;
        foreach (var tab in Tabs)
            foreach (var item in tab.Items)
                item.UpdateEditability(userRole);
    }

    private void OnSave()
    {
        var json = JsonSerializer.Serialize(_config);
        var saved = JsonSerializer.Deserialize<SystemConfig>(json) ?? new SystemConfig();

        foreach (var prop in typeof(SystemConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.CanWrite)
                prop.SetValue(_original, prop.GetValue(saved));
        }

        _configService.SaveConfig(_original);
        var changes = DiffConfig(_configBefore, JsonSerializer.Serialize(_original));
        var user = _authService.CurrentUser?.Username ?? "未知";
        _logService.Warn($"用户 [{user}] 变更了配置 >> {changes}");
        MessageBox.Show("配置已保存", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnClose()
    {
        RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel));
    }

    private string DiffConfig(string before, string after)
    {
        if (before == after) return "(无变更)";
        try
        {
            var beforeDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(before);
            var afterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(after);
            if (beforeDict == null || afterDict == null) return "(解析失败)";

            var changes = new List<string>();
            foreach (var key in afterDict.Keys)
            {
                var beforeVal = beforeDict.TryGetValue(key, out var b) ? b.ToString() : "(新)";
                var afterVal = afterDict[key].ToString();
                if (beforeVal != afterVal)
                {
                    var displayName = _propDisplayNames.TryGetValue(key, out var dn) ? dn : key;
                    changes.Add($"{displayName}：{beforeVal} -> {afterVal}");
                }
            }
            return changes.Count > 0 ? string.Join("; ", changes) : "(无变更)";
        }
        catch { return "(变更已记录)"; }
    }
}

public class ConfigTabViewModel : BindableBase
{
    public string TabName { get; set; } = "";
    public ObservableCollection<ConfigItemViewModel> Items { get; } = new();
}

public class ComboBoxOption
{
    public string Key { get; }
    public string Display { get; }
    public ComboBoxOption(string key, string display) { Key = key; Display = display; }
    public override string ToString() => Display;
}

public class ConfigItemViewModel : BindableBase
{
    private readonly ConfigPermission _permission;
    private readonly bool _isSystemParameter;

    public string DisplayName { get; }
    public string PropertyName { get; }
    public Type ValueType { get; }
    public string Description { get; }
    public ConfigControlType ControlType { get; }

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool IsStringType => ControlType == ConfigControlType.Auto && ValueType == typeof(string);
    public bool IsNumericType => ControlType == ConfigControlType.Auto &&
        (ValueType == typeof(int) || ValueType == typeof(double) || ValueType == typeof(float));
    public bool IsBoolType => ControlType == ConfigControlType.Auto && ValueType == typeof(bool);
    public bool IsComboBoxType => ControlType == ConfigControlType.ComboBox;
    public bool IsNavigationOrderType => ControlType == ConfigControlType.NavigationOrder;

    public ObservableCollection<ComboBoxOption> ComboBoxItems { get; } = new();

    private string _selectedComboBoxKey = "";
    public string SelectedComboBoxKey
    {
        get => _selectedComboBoxKey;
        set => SetProperty(ref _selectedComboBoxKey, value);
    }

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
        ConfigPermission permission, bool isSystemParameter, string description,
        ConfigControlType controlType = ConfigControlType.Auto)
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
