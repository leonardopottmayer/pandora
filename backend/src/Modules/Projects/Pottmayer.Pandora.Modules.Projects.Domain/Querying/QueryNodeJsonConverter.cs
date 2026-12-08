using System.Text.Json;
using System.Text.Json.Serialization;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>Reads and writes <see cref="QueryNode"/> by shape; a malformed node is a <see cref="JsonException"/>.</summary>
public sealed class QueryNodeJsonConverter : JsonConverter<QueryNode>
{
    public override QueryNode Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        ReadNode(JsonElement.ParseValue(ref reader));

    public static QueryNode ReadNode(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new JsonException("A query node is a JSON object.");
        if (Find(element, "and") is { } and) return new AndNode(ReadList(and));
        if (Find(element, "or") is { } or) return new OrNode(ReadList(or));
        if (Find(element, "not") is { } not) return new NotNode(ReadNode(not));
        // A condition still being written (no field or op yet) reads as one; checking it is the compiler's job.
        var field = Find(element, "field") is { ValueKind: JsonValueKind.String } f ? f.GetString()! : string.Empty;
        var op = Find(element, "op") is { ValueKind: JsonValueKind.String } o ? o.GetString()! : string.Empty;
        return new ConditionNode(field, op, Find(element, "value") is { } value ? ReadValue(value, nested: false) : null);
    }

    private static List<QueryNode> ReadList(JsonElement element) =>
        element.ValueKind == JsonValueKind.Array
            ? [.. element.EnumerateArray().Select(ReadNode)]
            : throw new JsonException("and / or take a list of nodes.");

    private static object? ReadValue(JsonElement element, bool nested) => element.ValueKind switch
    {
        JsonValueKind.Null or JsonValueKind.Undefined => null,
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.GetDecimal(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.Array when !nested => element.EnumerateArray().Select(e => ReadValue(e, nested: true)).ToList(),
        JsonValueKind.Object when !nested => ReadNode(element),
        _ => throw new JsonException("A condition's value is a string, a number, a boolean, a list of those or a node."),
    };

    private static JsonElement? Find(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) return property.Value;
        return null;
    }

    public override void Write(Utf8JsonWriter writer, QueryNode value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        switch (value)
        {
            case AndNode and:
                WriteList(writer, "and", and.Nodes, options);
                break;
            case OrNode or:
                WriteList(writer, "or", or.Nodes, options);
                break;
            case NotNode not:
                writer.WritePropertyName("not");
                Write(writer, not.Node, options);
                break;
            case ConditionNode condition:
                writer.WriteString("field", condition.Field);
                writer.WriteString("op", condition.Op);
                if (condition.Value is not null)
                {
                    writer.WritePropertyName("value");
                    WriteValue(writer, condition.Value, options);
                }
                break;
        }
        writer.WriteEndObject();
    }

    private void WriteList(Utf8JsonWriter writer, string name, IReadOnlyList<QueryNode> nodes, JsonSerializerOptions options)
    {
        writer.WriteStartArray(name);
        foreach (var node in nodes) Write(writer, node, options);
        writer.WriteEndArray();
    }

    private void WriteValue(Utf8JsonWriter writer, object? value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case null: writer.WriteNullValue(); break;
            case string s: writer.WriteStringValue(s); break;
            case decimal d: writer.WriteNumberValue(d); break;
            case bool b: writer.WriteBooleanValue(b); break;
            case QueryNode node: Write(writer, node, options); break;
            case System.Collections.IEnumerable list:
                writer.WriteStartArray();
                foreach (var item in list) WriteValue(writer, item, options);
                writer.WriteEndArray();
                break;
            default: writer.WriteStringValue(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)); break;
        }
    }
}
