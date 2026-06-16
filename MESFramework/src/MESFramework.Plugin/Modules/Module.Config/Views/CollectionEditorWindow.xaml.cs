using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using System.Windows;

namespace MESFramework.Module.Config.Views;

public partial class CollectionEditorWindow : Window
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true
    };

    private readonly Type _elementType;
    private readonly object? _originalValue;
    private readonly bool _isList;

    public ObservableCollection<CollectionItem> Items { get; } = new();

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
        DataContext = this;

        _elementType = valueType;
        _originalValue = currentValue;
        _isList = typeof(IList).IsAssignableFrom(valueType) ||
                  (valueType.IsGenericType && valueType.GetGenericTypeDefinition() == typeof(List<>));

        Title = $"编辑 - {displayName}";

        if (_isList && currentValue is IList list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                Items.Add(new CollectionItem
                {
                    Index = $"[{i}]",
                    Value = FormatValue(list[i])
                });
            }
        }
        else if (!_isList)
        {
            Items.Add(new CollectionItem
            {
                Index = "",
                Value = FormatValue(currentValue)
            });
        }
    }

    private string FormatValue(object? val)
    {
        if (val == null) return "";
        if (val is string s) return s;
        if (val.GetType().IsPrimitive || val is decimal) return val.ToString() ?? "";
        return JsonSerializer.Serialize(val, JsonOptions);
    }

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        Items.Add(new CollectionItem { Index = $"[{Items.Count}]", Value = "" });
    }

    private void RemoveButton_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedItem != null)
            Items.Remove(SelectedItem);
        Reindex();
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
                var json = Items.FirstOrDefault()?.Value ?? "{}";
                Result = JsonSerializer.Deserialize(json, _elementType);
            }

            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"解析失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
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
        if (targetType == typeof(bool)) return bool.TryParse(text, out var b) && b;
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

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
