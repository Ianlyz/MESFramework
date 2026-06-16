using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Windows;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using MESFramework.Core.Attributes;
using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;
using MESFramework.Core.Models;
using MESFramework.Module.Config.Views;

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
    private readonly Dictionary<string, ConfigSectionBase> _sectionInstances = new();
    private readonly Dictionary<string, string> _sectionClones = new();
    private Dictionary<string, string> _sectionStateBefore = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true
    };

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
    public DelegateCommand<ConfigItemViewModel?> OpenCollectionEditorCommand { get; }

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
        OpenCollectionEditorCommand = new DelegateCommand<ConfigItemViewModel?>(OnOpenCollectionEditor);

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
        BuildDisplayNameMap();

        // Clone sections for cancel-revert + capture state for diff
        _sectionClones.Clear();
        _sectionStateBefore.Clear();
        foreach (var section in _configSections)
        {
            var cloneJson = JsonSerializer.Serialize(section, section.GetType(), JsonOptions);
            _sectionClones[section.SectionName] = cloneJson;
            _sectionStateBefore[section.SectionName] = cloneJson;
        }

        // Populate sections from saved CustomSettings data
        foreach (var section in _configSections)
        {
            if (_config.CustomSettings.TryGetValue(section.SectionName, out var dict) &&
                dict.TryGetValue("_sectionData", out var sectionJson))
            {
                try
                {
                    var restored = JsonSerializer.Deserialize(sectionJson, section.GetType(), JsonOptions);
                    if (restored != null)
                    {
                        foreach (var prop in section.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                        {
                            if (prop.CanWrite && prop.Name != "SectionName")
                                prop.SetValue(section, prop.GetValue(restored));
                        }
                    }
                }
                catch { }
            }
        }

        // Re-clone after populate for cancel-revert
        _sectionClones.Clear();
        foreach (var section in _configSections)
        {
            var cloneJson = JsonSerializer.Serialize(section, section.GetType(), JsonOptions);
            _sectionClones[section.SectionName] = cloneJson;
        }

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
        foreach (var section in _configSections)
        {
            foreach (var prop in section.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (prop.Name == "SectionName") continue;
                var attr = prop.GetCustomAttribute<ConfigItemAttribute>();
                if (attr != null)
                    _propDisplayNames[section.SectionName + "." + prop.Name] = attr.DisplayName;
            }
        }
    }

    private static readonly string[] TabOrder =
    {
        "通用设置", "基本设置", "通信设置",
        "采集设置", "系统设置", "视觉设置"
    };

    private static readonly HashSet<string> NonExtensibleTabs = new()
    {
        "基本设置", "系统设置"
    };

    private void BuildTabs()
    {
        Tabs.Clear();
        _sectionInstances.Clear();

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

        var sectionMap = new Dictionary<string, ConfigSectionBase>();
        foreach (var section in _configSections)
        {
            if (!NonExtensibleTabs.Contains(section.SectionName))
            {
                sectionMap[section.SectionName] = section;
                _sectionInstances[section.SectionName] = section;
            }
        }

        foreach (var tabName in TabOrder)
        {
            var tab = new ConfigTabViewModel { TabName = tabName };

            if (groupedProps.TryGetValue(tabName, out var tabProps))
            {
                foreach (var prop in tabProps.OrderBy(p => p.GetCustomAttribute<ConfigItemAttribute>()!.Order))
                {
                    var attr = prop.GetCustomAttribute<ConfigItemAttribute>()!;
                    var value = prop.GetValue(_config);
                    var item = CreateConfigItem(attr.DisplayName, prop.PropertyType, value,
                        attr.Permission, attr.IsSystemParameter, attr.Description, attr.ControlType,
                        onChanged: v => WriteToSystemConfig(prop, v));
                    tab.Items.Add(item);
                }
            }

            if (sectionMap.TryGetValue(tabName, out var section))
            {
                foreach (var si in section.GetItems().OrderBy(si => si.Order))
                {
                    var instance = section;
                    var item = CreateConfigItem(si.DisplayName, si.ValueType, si.StringValue,
                        si.Permission, si.IsSystemParameter, si.Description, si.ControlType,
                        onChanged: v =>
                        {
                            instance.SetPropertyValue(si.Key, v);
                            si.StringValue = v?.ToString() ?? "";
                            si.OriginalValue = instance.GetType().GetProperty(si.Key)?.GetValue(instance);
                        });
                    if (si.ValueType.IsEnum)
                    {
                        foreach (var enumVal in Enum.GetValues(si.ValueType))
                            item.ComboBoxItems.Add(new ComboBoxOption(enumVal.ToString()!, enumVal.ToString()!));
                        item.SelectedComboBoxKey = si.StringValue;
                        item.PropertyChanged += (s, e) =>
                        {
                            if (e.PropertyName == nameof(ConfigItemViewModel.SelectedComboBoxKey))
                            {
                                item.Value = item.SelectedComboBoxKey;
                                instance.SetPropertyValue(si.Key, item.SelectedComboBoxKey);
                            }
                        };
                    }
                    tab.Items.Add(item);
                }
            }

            if (_config.CustomSettings.TryGetValue(tabName, out var customDict))
            {
                foreach (var kvp in customDict)
                {
                    var item = CreateConfigItem(kvp.Key, typeof(string), kvp.Value,
                        ConfigPermission.Engineer, false, "", ConfigControlType.Auto,
                        onChanged: null);
                    tab.Items.Add(item);
                }
            }

            Tabs.Add(tab);
        }

        RefreshEditability();
    }

    private ConfigItemViewModel CreateConfigItem(
        string displayName, Type valueType, object? value,
        ConfigPermission permission, bool isSystemParameter, string description,
        ConfigControlType controlType, Action<object?>? onChanged)
    {
        var item = new ConfigItemViewModel(displayName, valueType, value?.ToString() ?? "",
            permission, isSystemParameter, description, controlType);

        if (onChanged != null)
        {
            item.ValueChanged += (s, e) =>
            {
                try
                {
                    var targetType = Nullable.GetUnderlyingType(valueType) ?? valueType;
                    object? converted = ConvertValue(item.Value?.ToString(), targetType);
                    onChanged(converted);
                }
                catch { }
            };
        }

        if (controlType == ConfigControlType.ComboBox)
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

        if (controlType == ConfigControlType.NavigationOrder)
        {
            item.OpenOrderCommand = new DelegateCommand(() =>
            {
                var currentOrder = (item.Value?.ToString() ?? "")
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                var dialog = new NavigationOrderDialogViewModel(_navService.Items, currentOrder);
                dialog.OrderChanged += (newOrder) =>
                {
                    item.Value = newOrder;
                    onChanged?.Invoke(newOrder);
                    PersistToService();
                };
                dialog.ShowDialog();
            });
        }

        return item;
    }

    private void OnOpenCollectionEditor(ConfigItemViewModel? item)
    {
        if (item == null || !item.IsJsonType) return;

        // Find the section instance and its ConfigSectionItem for this item
        string? tabName = SelectedTab?.TabName;
        if (tabName == null) return;

        // Try to find the original value from section instances
        object? currentValue = null;
        if (_sectionInstances.TryGetValue(tabName, out var section))
        {
            foreach (var si in section.GetItems())
            {
                if (si.DisplayName == item.DisplayName)
                {
                    currentValue = si.OriginalValue ?? section.GetType()
                        .GetProperty(si.Key, BindingFlags.Public | BindingFlags.Instance)
                        ?.GetValue(section);
                    break;
                }
            }
        }

        // Determine element type for list
        Type editorType = item.ValueType;
        if (typeof(IList).IsAssignableFrom(editorType) || (editorType.IsGenericType && editorType.GetGenericTypeDefinition() == typeof(List<>)))
        {
            currentValue ??= Activator.CreateInstance(editorType);
        }
        else
        {
            currentValue ??= Activator.CreateInstance(editorType);
        }

        var editor = new CollectionEditorWindow(item.DisplayName, editorType, currentValue);
        editor.Owner = Application.Current.MainWindow;
        if (editor.ShowDialog() == true && editor.Result != null)
        {
            var json = JsonSerializer.Serialize(editor.Result, JsonOptions);
            item.Value = json;

            // Write back to the section instance
            if (_sectionInstances.TryGetValue(tabName, out var sec))
            {
                foreach (var si in sec.GetItems())
                {
                    if (si.DisplayName == item.DisplayName)
                    {
                        sec.SetPropertyValue(si.Key, editor.Result);
                        si.StringValue = json;
                        si.OriginalValue = editor.Result;
                        break;
                    }
                }
            }
        }
    }

    private static object? ConvertValue(string? text, Type targetType)
    {
        if (string.IsNullOrEmpty(text)) return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
        if (targetType.IsEnum) return Enum.Parse(targetType, text);
        if (targetType == typeof(string)) return text;
        if (targetType == typeof(bool)) return bool.TryParse(text, out var b) && b;
        if (targetType == typeof(int)) return int.TryParse(text, out var i) ? i : 0;
        if (targetType == typeof(double)) return double.TryParse(text, out var d) ? d : 0.0;
        if (targetType == typeof(float)) return float.TryParse(text, out var f) ? f : 0f;
        if (typeof(IList).IsAssignableFrom(targetType) || (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(List<>)))
        {
            var elemType = targetType.IsGenericType ? targetType.GenericTypeArguments[0] : typeof(object);
            var listType = typeof(List<>).MakeGenericType(elemType);
            return JsonSerializer.Deserialize(text, listType);
        }
        if (targetType.IsClass && targetType != typeof(string))
            return JsonSerializer.Deserialize(text, targetType);
        return Convert.ChangeType(text, targetType);
    }

    private void WriteToSystemConfig(PropertyInfo prop, object? value)
    {
        try
        {
            var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            if (targetType == typeof(bool) && value is bool bVal)
                prop.SetValue(_config, bVal);
            else if (targetType == typeof(int) && int.TryParse(value?.ToString(), out var iVal))
                prop.SetValue(_config, iVal);
            else if (targetType == typeof(double) && double.TryParse(value?.ToString(), out var dVal))
                prop.SetValue(_config, dVal);
            else if (value != null)
                prop.SetValue(_config, Convert.ChangeType(value, targetType));
        }
        catch { }
    }

    private void RefreshEditability()
    {
        var userRole = _authService.CurrentUser?.Role ?? UserRole.Operator;
        foreach (var tab in Tabs)
            foreach (var item in tab.Items)
                item.UpdateEditability(userRole);
    }

    private void PersistToService()
    {
        var json = JsonSerializer.Serialize(_config);
        var saved = JsonSerializer.Deserialize<SystemConfig>(json) ?? new SystemConfig();
        foreach (var prop in typeof(SystemConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.CanWrite)
                prop.SetValue(_original, prop.GetValue(saved));
        }
        foreach (var section in _configSections)
        {
            if (NonExtensibleTabs.Contains(section.SectionName)) continue;
            var sectionJson = JsonSerializer.Serialize(section, section.GetType(), JsonOptions);
            if (!_config.CustomSettings.ContainsKey(section.SectionName))
                _config.CustomSettings[section.SectionName] = new Dictionary<string, string>();
            _config.CustomSettings[section.SectionName]["_sectionData"] = sectionJson;
        }
        _original.CustomSettings = _config.CustomSettings;
        _configService.SaveConfig(_original);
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

        // Serialize sections into CustomSettings for persistence
        foreach (var section in _configSections)
        {
            if (NonExtensibleTabs.Contains(section.SectionName)) continue;
            var sectionJson = JsonSerializer.Serialize(section, section.GetType(), JsonOptions);
            if (!_config.CustomSettings.ContainsKey(section.SectionName))
                _config.CustomSettings[section.SectionName] = new Dictionary<string, string>();
            _config.CustomSettings[section.SectionName]["_sectionData"] = sectionJson;
        }
        _original.CustomSettings = _config.CustomSettings;

        _configService.SaveConfig(_original);
        var changes = DiffConfig(_configBefore, JsonSerializer.Serialize(_original));
        var user = _authService.CurrentUser?.Username ?? "未知";
        _logService.Warn($"用户 [{user}] 变更了配置 >> {changes}");
        MessageBox.Show("配置已保存", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void OnClose()
    {
        // Restore section instances from clones (cancel changes)
        foreach (var kvp in _sectionClones)
        {
            foreach (var section in _configSections)
            {
                if (section.SectionName == kvp.Key)
                {
                    try
                    {
                        var restored = JsonSerializer.Deserialize(kvp.Value, section.GetType(), JsonOptions);
                        if (restored != null)
                        {
                            foreach (var prop in section.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
                            {
                                if (prop.CanWrite && prop.Name != "SectionName")
                                    prop.SetValue(section, prop.GetValue(restored));
                            }
                        }
                    }
                    catch { }
                    break;
                }
            }
        }
        RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel));
    }

        private string DiffConfig(string before, string after)
    {
        try
        {
            var beforeDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(before);
            var afterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(after);
            if (beforeDict == null || afterDict == null) return "无变更";

            var changes = new List<string>();
            foreach (var key in afterDict.Keys)
            {
                if (key == "CustomSettings") continue;
                var bVal = beforeDict.TryGetValue(key, out var b) ? FormatJsonValue(b) : "新";
                var aVal = FormatJsonValue(afterDict[key]);
                if (bVal != aVal)
                {
                    var dn = _propDisplayNames.GetValueOrDefault(key, key);
                    changes.Add(dn + ": " + bVal + " -> " + aVal);
                }
            }
            return changes.Count > 0 ? string.Join("; ", changes) : "无变更";
        }
        catch { return "变更已记录"; }
    }

    private static string FormatJsonValue(JsonElement elem)
    {
        return elem.ValueKind switch
        {
            JsonValueKind.String => elem.GetString() ?? "",
            JsonValueKind.True => "true",
            JsonValueKind.False => "false",
            JsonValueKind.Null => "空",
            JsonValueKind.Array => "[...]",
            JsonValueKind.Object => "{...}",
            _ => elem.GetRawText()
        };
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
    public Type ValueType { get; }
    public string Description { get; }
    public ConfigControlType ControlType { get; }

    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    public bool IsStringType => ControlType == ConfigControlType.Auto && !ValueType.IsEnum && ValueType == typeof(string);
    public bool IsNumericType => ControlType == ConfigControlType.Auto && !ValueType.IsEnum &&
        (ValueType == typeof(int) || ValueType == typeof(double) || ValueType == typeof(float));
    public bool IsBoolType => ControlType == ConfigControlType.Auto && !ValueType.IsEnum && ValueType == typeof(bool);
    public bool IsEnumType => ValueType.IsEnum;
    public bool IsListType => !ValueType.IsEnum && !ValueType.IsPrimitive && ValueType != typeof(string) &&
        (typeof(System.Collections.IList).IsAssignableFrom(ValueType) ||
         (ValueType.IsGenericType && ValueType.GetGenericTypeDefinition() == typeof(List<>)));
    public bool IsComplexType => !ValueType.IsEnum && !ValueType.IsPrimitive && ValueType != typeof(string) &&
        ValueType.IsClass && !typeof(System.Collections.IList).IsAssignableFrom(ValueType) &&
        !(ValueType.IsGenericType && ValueType.GetGenericTypeDefinition() == typeof(List<>));
    public bool IsComboBoxType => ControlType == ConfigControlType.ComboBox;
    public bool IsNavigationOrderType => ControlType == ConfigControlType.NavigationOrder;
    public bool IsJsonType => IsListType || IsComplexType;

    public string CollectionLabel => IsListType ? "编辑列表" : "编辑";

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
        get => _value?.ToString() ?? "";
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

    public ConfigItemViewModel(string displayName, Type valueType, object? value,
        ConfigPermission permission, bool isSystemParameter, string description,
        ConfigControlType controlType = ConfigControlType.Auto)
    {
        DisplayName = displayName;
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
