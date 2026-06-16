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
    private readonly IEnumerable<IConfigSectionProvider> _sectionProviders;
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
    public DelegateCommand ResetCommand { get; }
    public DelegateCommand CloseCommand { get; }
    public DelegateCommand<ConfigItemViewModel?> AddCustomItemCommand { get; }
    public DelegateCommand<ConfigItemViewModel?> DeleteCustomItemCommand { get; }

    public event Action<IDialogResult>? RequestClose;

    public ConfigDialogViewModel(
        IAuthenticationService authService,
        IConfigurationService configService,
        INavigationService navService,
        ILogService logService,
        IEnumerable<IConfigSectionProvider> sectionProviders)
    {
        _authService = authService;
        _configService = configService;
        _navService = navService;
        _logService = logService;
        _sectionProviders = sectionProviders;

        SaveCommand = new DelegateCommand(OnSave);
        ResetCommand = new DelegateCommand(OnReset);
        CloseCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
        AddCustomItemCommand = new DelegateCommand<ConfigItemViewModel?>(OnAddCustomItem);
        DeleteCustomItemCommand = new DelegateCommand<ConfigItemViewModel?>(OnDeleteCustomItem);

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
        _config = _configService.GetConfig();
        _configBefore = JsonSerializer.Serialize(_config);
        BuildDisplayNameMap();
        BuildTabs();
        SelectedTab = Tabs.FirstOrDefault();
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

    private static readonly HashSet<string> LockedTabs = new()
    {
        "基本设置", "系统设置"
    };

    private void BuildTabs()
    {
        Tabs.Clear();

        // Collect SystemConfig properties by group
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

        // Collect section providers by section name
        var providerMap = _sectionProviders.ToDictionary(p => p.SectionName, p => p);

        foreach (var tabName in TabOrder)
        {
            var canAdd = !LockedTabs.Contains(tabName);
            var tab = new ConfigTabViewModel { TabName = tabName, CanAdd = canAdd };

            // 1) SystemConfig properties for this tab
            if (groupedProps.TryGetValue(tabName, out var tabProps))
            {
                foreach (var prop in tabProps.OrderBy(p => p.GetCustomAttribute<ConfigItemAttribute>()!.Order))
                {
                    var attr = prop.GetCustomAttribute<ConfigItemAttribute>()!;
                    var value = prop.GetValue(_config);
                    var item = CreateConfigItem(attr, prop, value, isCustom: false);
                    tab.Items.Add(item);
                }
            }

            // 2) Section provider items (Host-defined)
            if (providerMap.TryGetValue(tabName, out var provider))
            {
                foreach (var sectionItem in provider.GetItems())
                {
                    tab.Items.Add(new ConfigItemViewModel(
                        sectionItem.DisplayName, sectionItem.Key, typeof(string),
                        sectionItem.Value, ConfigPermission.Engineer, false, sectionItem.Description,
                        isCustom: true));
                }
            }

            // 3) Dynamic custom items from CustomSettings dictionary
            if (_config.CustomSettings.TryGetValue(tabName, out var customDict))
            {
                foreach (var kvp in customDict)
                {
                    tab.Items.Add(new ConfigItemViewModel(
                        kvp.Key, kvp.Key, typeof(string),
                        kvp.Value, ConfigPermission.Engineer, false, "",
                        isCustom: true));
                }
            }

            Tabs.Add(tab);
        }

        RefreshEditability();
    }

    private ConfigItemViewModel CreateConfigItem(ConfigItemAttribute attr, PropertyInfo prop, object? value, bool isCustom)
    {
        var item = new ConfigItemViewModel(
            attr.DisplayName, prop.Name, prop.PropertyType, value,
            attr.Permission, attr.IsSystemParameter, attr.Description, attr.ControlType, isCustom);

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

    private void OnAddCustomItem(ConfigItemViewModel? _)
    {
        if (SelectedTab == null || !SelectedTab.CanAdd) return;

        var key = "新参数";
        var newItem = new ConfigItemViewModel(key, key, typeof(string), "",
            ConfigPermission.Engineer, false, "", isCustom: true);

        newItem.ValueChanged += (s, e) => OnCustomItemChanged(SelectedTab.TabName);
        SelectedTab.Items.Add(newItem);
        OnCustomItemChanged(SelectedTab.TabName);
    }

    private void OnDeleteCustomItem(ConfigItemViewModel? item)
    {
        if (item == null || SelectedTab == null) return;
        SelectedTab.Items.Remove(item);
        OnCustomItemChanged(SelectedTab.TabName);
    }

    private void OnCustomItemChanged(string tabName)
    {
        if (!_config.CustomSettings.ContainsKey(tabName))
            _config.CustomSettings[tabName] = new();

        var dict = _config.CustomSettings[tabName];
        dict.Clear();
        var tab = Tabs.FirstOrDefault(t => t.TabName == tabName);
        if (tab != null)
        {
            foreach (var item in tab.Items.Where(i => i.IsCustom))
            {
                dict[item.DisplayName] = item.Value?.ToString() ?? "";
            }
        }
    }

    private void OnSave()
    {
        // Sync all custom tab items back to CustomSettings
        foreach (var tab in Tabs.Where(t => t.CanAdd))
            OnCustomItemChanged(tab.TabName);

        _configService.SaveConfig(_config);
        var changes = DiffConfig(_configBefore, JsonSerializer.Serialize(_config));
        var user = _authService.CurrentUser?.Username ?? "未知";
        _logService.Warn($"用户 [{user}] 变更了配置 >> {changes}");
        MessageBox.Show("配置已保存", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnReset()
    {
        var result = MessageBox.Show("确定要重置所有配置为默认值吗？", "确认",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (result == MessageBoxResult.Yes)
        {
            var user = _authService.CurrentUser?.Username ?? "未知";
            _logService.Warn($"用户 [{user}] 重置了配置为默认值");
            _configService.ResetToDefault();
            _config = _configService.GetConfig();
            _configBefore = JsonSerializer.Serialize(_config);
            BuildTabs();
        }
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
    public bool CanAdd { get; set; }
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
    public bool IsCustom { get; }

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool IsStringType => !IsCustom && ControlType == ConfigControlType.Auto && ValueType == typeof(string);
    public bool IsNumericType => !IsCustom && ControlType == ConfigControlType.Auto &&
        (ValueType == typeof(int) || ValueType == typeof(double) || ValueType == typeof(float));
    public bool IsBoolType => !IsCustom && ControlType == ConfigControlType.Auto && ValueType == typeof(bool);
    public bool IsComboBoxType => !IsCustom && ControlType == ConfigControlType.ComboBox;
    public bool IsNavigationOrderType => !IsCustom && ControlType == ConfigControlType.NavigationOrder;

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
        ConfigControlType controlType = ConfigControlType.Auto, bool isCustom = false)
    {
        DisplayName = displayName;
        PropertyName = propertyName;
        ValueType = valueType;
        Value = value;
        _permission = permission;
        _isSystemParameter = isSystemParameter;
        Description = description;
        ControlType = controlType;
        IsCustom = isCustom;
    }

    public void UpdateEditability(UserRole userRole)
    {
        if (userRole == UserRole.Developer) IsEditable = true;
        else if (userRole == UserRole.Engineer) IsEditable = !_isSystemParameter && _permission <= ConfigPermission.Engineer;
        else IsEditable = false;
    }
}
