using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Fields;

/// <summary>
/// What each <see cref="FieldType"/> means: the shape of its config, which values fit it and how a value reads as text.
/// One switch per concern keeps every type in view; the spec's shared <c>IFieldType</c> engine can grow out of this
/// when Databases needs it.
/// </summary>
public static partial class FieldRules
{
    public const int TextDefaultMaxLength = 255;
    public const int TextMaxLength = 1000;
    public const int LongTextMaxLength = 10000;
    public const int UrlMaxLength = 2000;
    public const int OptionIdMaxLength = 40;
    public const int OptionLabelMaxLength = 60;

    /// <summary>The config in its canonical JSON form, or null when it does not fit the type. Unknown keys are dropped.</summary>
    public static string? NormalizeConfig(FieldType type, JsonElement config)
    {
        if (config.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null) config = JsonDocument.Parse("{}").RootElement;
        if (config.ValueKind != JsonValueKind.Object) return null;
        var result = new JsonObject();

        if (type == FieldType.Text)
        {
            if (!TryGet(config, "maxLength", out var max)) return result.ToJsonString();
            if (!max.TryGetInt32(out var length) || length is < 1 or > TextMaxLength) return null;
            result["maxLength"] = length;
        }
        else if (type == FieldType.Number)
        {
            long? min = null, maxValue = null;
            if (TryGet(config, "min", out var m)) { if (!m.TryGetInt64(out var v)) return null; min = v; result["min"] = v; }
            if (TryGet(config, "max", out var x)) { if (!x.TryGetInt64(out var v)) return null; maxValue = v; result["max"] = v; }
            if (min > maxValue) return null;
        }
        else if (type == FieldType.Decimal)
        {
            decimal? min = null, maxValue = null;
            if (TryGet(config, "min", out var m)) { if (!m.TryGetDecimal(out var v)) return null; min = v; result["min"] = v; }
            if (TryGet(config, "max", out var x)) { if (!x.TryGetDecimal(out var v)) return null; maxValue = v; result["max"] = v; }
            if (min > maxValue) return null;
        }
        else if (type == FieldType.SingleSelect || type == FieldType.MultiSelect)
        {
            if (!TryGet(config, "options", out var options) || options.ValueKind != JsonValueKind.Array || options.GetArrayLength() == 0)
                return null;
            var list = new JsonArray();
            var ids = new HashSet<string>();
            var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var option in options.EnumerateArray())
            {
                if (option.ValueKind != JsonValueKind.Object) return null;
                var id = TryGet(option, "id", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString()!.Trim() : "";
                var label = TryGet(option, "label", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString()!.Trim() : "";
                if (id.Length is 0 or > OptionIdMaxLength || label.Length is 0 or > OptionLabelMaxLength) return null;
                if (!ids.Add(id) || !labels.Add(label)) return null;
                var node = new JsonObject { ["id"] = id, ["label"] = label };
                if (TryGet(option, "color", out var c) && c.ValueKind != JsonValueKind.Null)
                {
                    if (c.ValueKind != JsonValueKind.String || !ColorPattern().IsMatch(c.GetString()!)) return null;
                    node["color"] = c.GetString();
                }
                list.Add(node);
            }
            result["options"] = list;
        }

        return result.ToJsonString();
    }

    /// <summary>
    /// Checks a value against the field and gives it in its stored form. True with a null <paramref name="normalized"/>
    /// means "no value" (null, empty string or empty list). A user value is only checked for shape here: whether the
    /// user is a project member is up to the caller.
    /// </summary>
    public static bool TryNormalize(CustomField field, JsonElement value, out JsonNode? normalized)
    {
        normalized = null;
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return true;
        if (value.ValueKind == JsonValueKind.String && value.GetString()!.Trim().Length == 0) return true;
        if (value.ValueKind == JsonValueKind.Array && value.GetArrayLength() == 0) return true;

        using var doc = JsonDocument.Parse(field.Config);
        var config = doc.RootElement;
        var type = field.Type;

        if (type == FieldType.Boolean)
        {
            if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return false;
            normalized = value.GetBoolean();
            return true;
        }
        if (type == FieldType.Number)
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt64(out var n)) return false;
            if (TryGet(config, "min", out var min) && n < min.GetInt64()) return false;
            if (TryGet(config, "max", out var max) && n > max.GetInt64()) return false;
            normalized = n;
            return true;
        }
        if (type == FieldType.Decimal)
        {
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var d)) return false;
            if (TryGet(config, "min", out var min) && d < min.GetDecimal()) return false;
            if (TryGet(config, "max", out var max) && d > max.GetDecimal()) return false;
            normalized = d;
            return true;
        }
        if (type == FieldType.MultiSelect)
        {
            if (value.ValueKind != JsonValueKind.Array) return false;
            var given = new List<string>();
            foreach (var id in value.EnumerateArray())
            {
                if (id.ValueKind != JsonValueKind.String) return false;
                given.Add(id.GetString()!);
            }
            var optionIds = OptionIds(config);
            if (given.Any(id => !optionIds.Contains(id))) return false;
            // Stored distinct and in the options' order, so the same choice always reads the same.
            normalized = new JsonArray([.. optionIds.Where(given.Contains).Select(id => (JsonNode)id)]);
            return true;
        }

        if (value.ValueKind != JsonValueKind.String) return false;
        var text = value.GetString()!;

        if (type == FieldType.Text)
        {
            text = text.Trim();
            var maxLength = TryGet(config, "maxLength", out var m) ? m.GetInt32() : TextDefaultMaxLength;
            if (text.Length > maxLength) return false;
            normalized = text;
        }
        else if (type == FieldType.LongText)
        {
            if (text.Length > LongTextMaxLength) return false;
            normalized = text;
        }
        else if (type == FieldType.Date)
        {
            if (!DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return false;
            normalized = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }
        else if (type == FieldType.DateTime)
        {
            // The offset is part of the value: a time without one is ambiguous, so it is refused.
            text = text.Trim();
            if (!DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var kind)
                || kind.Kind == DateTimeKind.Unspecified
                || !DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
                return false;
            normalized = at.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
        }
        else if (type == FieldType.SingleSelect)
        {
            if (!OptionIds(config).Contains(text)) return false;
            normalized = text;
        }
        else if (type == FieldType.Url)
        {
            text = text.Trim();
            if (text.Length > UrlMaxLength || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return false;
            normalized = text;
        }
        else if (type == FieldType.User)
        {
            if (!Guid.TryParse(text, out var userId)) return false;
            normalized = userId.ToString();
        }
        else return false;

        return true;
    }

    /// <summary>A stored value as history text: option labels instead of ids, dates as yyyy-MM-dd, numbers invariant.</summary>
    public static string? ToText(CustomField field, JsonElement value)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Null or JsonValueKind.Undefined:
                return null;
            case JsonValueKind.True or JsonValueKind.False:
                return value.GetBoolean() ? "true" : "false";
            case JsonValueKind.Number:
                return value.TryGetInt64(out var n)
                    ? n.ToString(CultureInfo.InvariantCulture)
                    : value.GetDecimal().ToString("0.############", CultureInfo.InvariantCulture);
            case JsonValueKind.Array:
                var labels = value.EnumerateArray().Select(id => Label(field, id.ToString())).ToList();
                return labels.Count == 0 ? null : string.Join(", ", labels);
            case JsonValueKind.String when field.Type == FieldType.SingleSelect:
                return Label(field, value.GetString()!);
            default:
                return value.ToString();
        }
    }

    /// <summary>An option's label; an option removed from the field since reads as its id.</summary>
    private static string Label(CustomField field, string id)
    {
        using var doc = JsonDocument.Parse(field.Config);
        if (TryGet(doc.RootElement, "options", out var options) && options.ValueKind == JsonValueKind.Array)
            foreach (var option in options.EnumerateArray())
                if (option.GetProperty("id").GetString() == id) return option.GetProperty("label").GetString()!;
        return id;
    }

    private static List<string> OptionIds(JsonElement config) =>
        TryGet(config, "options", out var options) && options.ValueKind == JsonValueKind.Array
            ? [.. options.EnumerateArray().Select(o => o.GetProperty("id").GetString()!)]
            : [];

    private static bool TryGet(JsonElement element, string name, out JsonElement value)
    {
        value = default;
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out value) && value.ValueKind != JsonValueKind.Null;
    }

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")]
    private static partial Regex ColorPattern();
}
