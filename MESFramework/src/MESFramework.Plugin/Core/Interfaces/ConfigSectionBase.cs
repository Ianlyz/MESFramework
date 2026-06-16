using System.Collections;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using MESFramework.Core.Attributes;
using MESFramework.Core.Enums;

namespace MESFramework.Core.Interfaces;

/// <summary>
/// ????????Host ??? Models ?????????????????????
/// ?? [ConfigItem] ??? public ?????????????
/// ??????????????
/// </summary>
public abstract class ConfigSectionBase
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        WriteIndented = true
    };

    /// <summary>??????? Tab ??</summary>
    public abstract string SectionName { get; }

    /// <summary>??????????????? [ConfigItem] ???</summary>
    public IEnumerable<ConfigSectionItem> GetItems()
    {
        foreach (var prop in GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (prop.Name == nameof(SectionName)) continue;
            var attr = prop.GetCustomAttribute<ConfigItemAttribute>();
            if (attr == null) continue;

            var rawValue = prop.GetValue(this);
            yield return new ConfigSectionItem
            {
                Key = prop.Name,
                DisplayName = attr.DisplayName,
                StringValue = FormatForDisplay(rawValue, prop.PropertyType),
                Description = attr.Description ?? "",
                ValueType = prop.PropertyType,
                OriginalValue = rawValue,
                Permission = attr.Permission,
                IsSystemParameter = attr.IsSystemParameter,
                ControlType = attr.ControlType,
                Order = attr.Order
            };
        }
    }

    /// <summary>????????</summary>
    public void SetPropertyValue(string propertyName, object? value)
    {
        var prop = GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (prop == null || !prop.CanWrite) return;

        try
        {
            var targetType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;

            // If value is already the correct type, set directly
            if (value != null && targetType.IsAssignableFrom(value.GetType()))
            {
                prop.SetValue(this, value);
                return;
            }

            if (value == null || value is string s && string.IsNullOrEmpty(s))
            {
                prop.SetValue(this, targetType.IsValueType ? Activator.CreateInstance(targetType) : null);
                return;
            }

            if (targetType.IsEnum)
            {
                prop.SetValue(this, Enum.Parse(targetType, value.ToString()!));
                return;
            }

            if (targetType == typeof(string))
            {
                prop.SetValue(this, value.ToString());
                return;
            }

            if (typeof(IList).IsAssignableFrom(targetType) || (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(List<>)))
            {
                var json = value is string str ? str : JsonSerializer.Serialize(value, JsonOptions);
                var elementType = targetType.IsGenericType ? targetType.GenericTypeArguments[0] : typeof(object);
                var listType = typeof(List<>).MakeGenericType(elementType);
                var deserialized = JsonSerializer.Deserialize(json, listType);
                prop.SetValue(this, deserialized);
                return;
            }

            if (targetType.IsClass && targetType != typeof(string))
            {
                var json = value is string str2 ? str2 : JsonSerializer.Serialize(value, JsonOptions);
                var deserialized = JsonSerializer.Deserialize(json, targetType);
                prop.SetValue(this, deserialized);
                return;
            }

            prop.SetValue(this, Convert.ChangeType(value, targetType));
        }
        catch { }
    }

    private static string FormatForDisplay(object? value, Type type)
    {
        if (value == null) return "";
        if (type.IsEnum) return value.ToString() ?? "";
        if (type == typeof(string)) return value.ToString() ?? "";
        if (typeof(IList).IsAssignableFrom(type) || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)))
            return JsonSerializer.Serialize(value, JsonOptions);
        if (type.IsClass && type != typeof(string))
            return JsonSerializer.Serialize(value, JsonOptions);
        return value.ToString() ?? "";
    }
}

/// <summary>
/// ??????????
/// </summary>
public class ConfigSectionItem
{
    public string Key { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string StringValue { get; set; } = "";
    public string Description { get; set; } = "";
    public Type ValueType { get; set; } = typeof(string);
    public object? OriginalValue { get; set; }
    public ConfigPermission Permission { get; set; }
    public bool IsSystemParameter { get; set; }
    public ConfigControlType ControlType { get; set; } = ConfigControlType.Auto;
    public int Order { get; set; }
}
