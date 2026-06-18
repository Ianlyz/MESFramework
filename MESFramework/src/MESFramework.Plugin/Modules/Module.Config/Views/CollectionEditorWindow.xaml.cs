using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Windows;
using MESFramework.Core.Attributes;

namespace MESFramework.Module.Config.Views;

public partial class CollectionEditorWindow : Window
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true
    };

    private static readonly HashSet<Type> SimpleTypes = new()
    {
        typeof(string), typeof(int), typeof(double), typeof(float),
        typeof(long), typeof(decimal), typeof(short), typeof(byte)
    };

    private readonly Type _elementType;
    private readonly object? _originalValue;
    private readonly bool _isList;

    public Visibility IsListMode => _isList ? Visibility.Visible : Visibility.Collapsed;
    public Visibility IsEntityMode => !_isList ? Visibility.Visible : Visibility.Collapsed;

    public ObservableCollection<CollectionItem> Items { get; } = new();
    public ObservableCollection<FieldItem> Fields { get; } = new();

    private CollectionItem? _selectedItem;
    public CollectionItem? SelectedItem
    {
        get => _selectedItem;
        set { _selectedItem = value; OnPropertyChanged(); }
    }

    public new string Title
    {
        get => base.Title;
        set => base.Title = value;
    }

    public object? Result { get; private set; }

    public CollectionEditorWindow(string displayName, Type valueType, object? currentValue)
    {
        InitializeComponent();

        _elementType = valueType;
        _originalValue = currentValue;
        _isList = typeof(IList).IsAssignableFrom(valueType) ||
                  (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(List<>));

        Title = $"\u7f16\u8f91 - {displayName}";

        if (_isList)
        {
            var elementType = valueType.IsGenericType
                ? valueType.GenericTypeArguments[0]
                : typeof(object);

            if (currentValue is IList list)
            {
                for (int i = 0; i < list.Count; i++)
                    Items.Add(CreateListItem(i, list[i], elementType));
            }
        }
        else
        {
            foreach (var prop in valueType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var attr = prop.GetCustomAttribute<ConfigItemAttribute>();
                if (attr == null) continue;

                var rawValue = currentValue != null ? prop.GetValue(currentValue) : null;
                Fields.Add(CreateFieldItem(prop, attr, rawValue));
            }
        }

        DataContext = this;
    }

    private static CollectionItem CreateListItem(int index, object? value, Type elementType)
    {
        var item = new CollectionItem
        {
            Index = $"[{index}]",
            Value = FormatValue(value)
        };

        if (IsSimpleType(elementType))
        {
            item.IsSimpleEditor = Visibility.Visible;
            item.IsNestedEditor = Visibility.Collapsed;
        }
        else
        {
            item.IsSimpleEditor = Visibility.Collapsed;
            item.IsNestedEditor = Visibility.Visible;
        }

        return item;
    }

    private static FieldItem CreateFieldItem(PropertyInfo prop, ConfigItemAttribute attr, object? value)
    {
        var propType = prop.PropertyType;

        var field = new FieldItem
        {
            Key = prop.Name,
            DisplayName = attr.DisplayName,
            OriginalValue = value,
            ElementType = propType
        };

        if (propType == typeof(bool))
        {
            field.IsSimpleEditor = Visibility.Collapsed;
            field.IsBoolEditor = Visibility.Visible;
            field.IsNestedEditor = Visibility.Collapsed;
            field.BoolValue = value is bool b && b;
            field.Value = field.BoolValue.ToString();
        }
        else if (IsSimpleType(propType) || propType.IsEnum)
        {
            field.IsSimpleEditor = Visibility.Visible;
            field.IsBoolEditor = Visibility.Collapsed;
            field.IsNestedEditor = Visibility.Collapsed;
            field.Value = FormatValue(value);
        }
        else
        {
            field.IsSimpleEditor = Visibility.Collapsed;
            field.IsBoolEditor = Visibility.Collapsed;
            field.IsNestedEditor = Visibility.Visible;
            field.Value = FormatValue(value);
        }

        return field;
    }

    private static bool IsSimpleType(Type type)
    {
        if (SimpleTypes.Contains(type)) return true;
        if (type.IsEnum) return true;
        if (Nullable.GetUnderlyingType(type) is Type underlying)
            return IsSimpleType(underlying);
        return false;
    }

    private static string FormatValue(object? val)
    {
        if (val == null) return "";
        if (val is string s) return s;
        if (val.GetType().IsEnum) return val.ToString() ?? "";
        if (val.GetType().IsPrimitive || val is decimal) return val.ToString() ?? "";
        return JsonSerializer.Serialize(val, JsonOptions);
    }

    private void EditNestedButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not CollectionItem item) return;

        var elementType = _elementType.IsGenericType
            ? _elementType.GenericTypeArguments[0]
            : typeof(object);

        object? currentValue = null;
        try
        {
            if (!string.IsNullOrEmpty(item.Value))
                currentValue = JsonSerializer.Deserialize(item.Value, elementType);
        }
        catch { }
        currentValue ??= Activator.CreateInstance(elementType);

        var nestedEditor = new CollectionEditorWindow(item.Index, elementType, currentValue);
        nestedEditor.Owner = this;
        if (nestedEditor.ShowDialog() == true && nestedEditor.Result != null)
        {
            item.Value = JsonSerializer.Serialize(nestedEditor.Result, JsonOptions);
        }
    }

    private void EditNestedFieldButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement fe || fe.DataContext is not FieldItem field) return;

        object? currentValue = field.OriginalValue ?? Activator.CreateInstance(field.ElementType);

        var nestedEditor = new CollectionEditorWindow(field.DisplayName, field.ElementType, currentValue);
        nestedEditor.Owner = this;
        if (nestedEditor.ShowDialog() == true && nestedEditor.Result != null)
        {
            field.OriginalValue = nestedEditor.Result;
            field.Value = JsonSerializer.Serialize(nestedEditor.Result, JsonOptions);
        }
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var elementType = _elementType.IsGenericType
            ? _elementType.GenericTypeArguments[0]
            : typeof(object);
        var defaultVal = elementType.IsValueType ? Activator.CreateInstance(elementType) : null;
        Items.Add(CreateListItem(Items.Count, defaultVal, elementType));
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedItem == null) return;

        var removedIndex = Items.IndexOf(SelectedItem);
        Items.Remove(SelectedItem);
        Reindex();

        if (Items.Count == 0)
        {
            SelectedItem = null;
            return;
        }

        var nextIndex = Math.Min(removedIndex, Items.Count - 1);
        SelectedItem = Items[nextIndex];
    }

    private void ListItem_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: CollectionItem item })
            SelectedItem = item;
    }

    private void Reindex()
    {
        for (int i = 0; i < Items.Count; i++)
            Items[i].Index = $"[{i}]";
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (_isList)
            {
                var elementType = _elementType.IsGenericType
                    ? _elementType.GenericTypeArguments[0]
                    : typeof(object);
                var listType = typeof(List<>).MakeGenericType(elementType);
                var newList = (IList)Activator.CreateInstance(listType)!;

                foreach (var item in Items)
                {
                    object? parsed = ParseValue(item.Value, elementType);
                    newList.Add(parsed);
                }
                Result = newList;
            }
            else
            {
                var instance = Activator.CreateInstance(_elementType);
                foreach (var field in Fields)
                {
                    var prop = _elementType.GetProperty(field.Key,
                        BindingFlags.Public | BindingFlags.Instance);
                    if (prop == null || !prop.CanWrite) continue;

                    object? parsed;
                    if (field.IsBoolEditor == Visibility.Visible)
                        parsed = field.BoolValue;
                    else if (field.IsNestedEditor == Visibility.Visible)
                        parsed = field.OriginalValue;
                    else
                        parsed = ParseValue(field.Value, prop.PropertyType);

                    prop.SetValue(instance, parsed);
                }
                Result = instance;
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"\u89e3\u6790\u5931\u8d25: {ex.Message}", "\u9519\u8bef",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Result = _originalValue;
        DialogResult = false;
        Close();
    }

    private static object? ParseValue(string? text, Type targetType)
    {
        if (string.IsNullOrEmpty(text))
            return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
        if (targetType == typeof(string)) return text;
        if (targetType.IsEnum) return Enum.Parse(targetType, text);
        if (targetType == typeof(int)) return int.TryParse(text, out var i) ? i : 0;
        if (targetType == typeof(double)) return double.TryParse(text, out var d) ? d : 0.0;
        if (targetType == typeof(float)) return float.TryParse(text, out var f) ? f : 0f;
        if (targetType == typeof(bool)) return bool.TryParse(text, out var b) && b;
        if (targetType == typeof(decimal)) return decimal.TryParse(text, out var dec) ? dec : 0m;
        if (targetType == typeof(long)) return long.TryParse(text, out var l) ? l : 0L;
        if (typeof(IList).IsAssignableFrom(targetType) ||
            (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(List<>)))
        {
            return JsonSerializer.Deserialize(text, targetType);
        }
        if (targetType.IsClass && targetType != typeof(string))
            return JsonSerializer.Deserialize(text, targetType);
        return Convert.ChangeType(text, targetType);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class CollectionItem : INotifyPropertyChanged
{
    private string _index = "";
    public string Index { get => _index; set { _index = value; OnPropertyChanged(); } }

    private string _value = "";
    public string Value { get => _value; set { _value = value; OnPropertyChanged(); } }

    private Visibility _isSimpleEditor = Visibility.Visible;
    public Visibility IsSimpleEditor
    {
        get => _isSimpleEditor;
        set { _isSimpleEditor = value; OnPropertyChanged(); }
    }

    private Visibility _isNestedEditor = Visibility.Collapsed;
    public Visibility IsNestedEditor
    {
        get => _isNestedEditor;
        set { _isNestedEditor = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class FieldItem : INotifyPropertyChanged
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public Type ElementType { get; set; } = typeof(string);
    public object? OriginalValue { get; set; }

    private string _value = "";
    public string Value { get => _value; set { _value = value; OnPropertyChanged(); } }

    private Visibility _isSimpleEditor = Visibility.Visible;
    public Visibility IsSimpleEditor
    {
        get => _isSimpleEditor;
        set { _isSimpleEditor = value; OnPropertyChanged(); }
    }

    private Visibility _isBoolEditor = Visibility.Collapsed;
    public Visibility IsBoolEditor
    {
        get => _isBoolEditor;
        set { _isBoolEditor = value; OnPropertyChanged(); }
    }

    private Visibility _isNestedEditor = Visibility.Collapsed;
    public Visibility IsNestedEditor
    {
        get => _isNestedEditor;
        set { _isNestedEditor = value; OnPropertyChanged(); }
    }

    private bool _boolValue;
    public bool BoolValue
    {
        get => _boolValue;
        set
        {
            if (_boolValue != value)
            {
                _boolValue = value;
                OnPropertyChanged();
                Value = value.ToString();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
