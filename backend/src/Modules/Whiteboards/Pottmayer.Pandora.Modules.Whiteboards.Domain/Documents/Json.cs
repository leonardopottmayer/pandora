using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>Small readers over <see cref="JsonNode"/> the document checks share.</summary>
public static class Json
{
    public static string? AsString(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;

    public static bool IsNumber(JsonNode? node, out double number)
    {
        number = 0;
        if (node is not JsonValue value || value.GetValueKind() != JsonValueKind.Number) return false;
        // A parsed number and one set in memory (an int, a double) read alike through their JSON text.
        number = double.Parse(value.ToJsonString(), CultureInfo.InvariantCulture);
        return double.IsFinite(number);
    }

    public static bool IsBool(JsonNode? node) => node?.GetValueKind() is JsonValueKind.True or JsonValueKind.False;

    /// <summary>Absent, or a string from <paramref name="values"/>.</summary>
    public static bool AbsentOrOneOf(JsonNode? node, IReadOnlyList<string> values) =>
        node is null || values.Contains(AsString(node));

    /// <summary>The first key of <paramref name="obj"/> not in <paramref name="allowed"/>, or null.</summary>
    public static string? UnknownKey(JsonObject obj, IReadOnlyCollection<string> allowed) =>
        obj.Select(p => p.Key).FirstOrDefault(k => !allowed.Contains(k));

    /// <summary>"a, b or c", for messages.</summary>
    public static string List(IReadOnlyList<string> values) =>
        values.Count == 1 ? values[0] : string.Join(", ", values.Take(values.Count - 1)) + " or " + values[^1];
}
