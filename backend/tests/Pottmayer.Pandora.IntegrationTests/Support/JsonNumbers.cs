using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.IntegrationTests.Support;

/// <summary>
/// The API writes decimals and longs as strings (Tars spec/json.md); the MCP tools write them as numbers.
/// These read either, and compare a REST body with an MCP result by value.
/// </summary>
internal static class JsonNumbers
{
    public static decimal Dec(this JsonNode node) =>
        node.GetValueKind() == JsonValueKind.String ? decimal.Parse(node.GetValue<string>(), CultureInfo.InvariantCulture) : node.GetValue<decimal>();

    public static decimal Dec(this JsonElement element) =>
        element.ValueKind == JsonValueKind.String ? decimal.Parse(element.GetString()!, CultureInfo.InvariantCulture) : element.GetDecimal();

    /// <summary>The JSON with every number, and every string that is a decimal, written the same way.</summary>
    public static string Normalized(JsonElement element) => Normalize(JsonNode.Parse(element.GetRawText()))?.ToJsonString() ?? "null";

    private static JsonNode? Normalize(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.Select(p => KeyValuePair.Create(p.Key, Normalize(p.Value)))),
        JsonArray a => new JsonArray([.. a.Select(Normalize)]),
        JsonValue v when v.GetValueKind() == JsonValueKind.Number => Canonical(v.GetValue<decimal>()),
        JsonValue v when v.GetValueKind() == JsonValueKind.String
            && decimal.TryParse(v.GetValue<string>(), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d)
            => Canonical(d),
        _ => node?.DeepClone(),
    };

    private static JsonValue Canonical(decimal d) => JsonValue.Create(d.ToString("0.############################", CultureInfo.InvariantCulture));
}
