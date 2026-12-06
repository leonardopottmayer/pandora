using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

/// <summary>
/// The rich text of descriptions and comments: a Notes block document (<c>{ "version": 1, "blocks": [...] }</c>,
/// docs/modules/notes/en/blocks.md). Like Notes, the backend checks the shape only; what each block means is the
/// editor's business. Agents write and read it as plain text through <see cref="FromText"/> and <see cref="ToText"/>.
/// </summary>
public static class RichText
{
    public const int MaxLength = 1_000_000;

    /// <summary>A JSON object with a <c>blocks</c> list, within <see cref="MaxLength"/>.</summary>
    public static bool IsValid(string json)
    {
        if (json.Length > MaxLength) return false;
        try
        {
            return JsonNode.Parse(json) is JsonObject root && root["blocks"] is JsonArray;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Plain text as blocks, one per non-empty line: <c># </c> to <c>### </c> become headings, <c>- </c> or <c>* </c>
    /// bullets, <c>1. </c> numbered items, the rest paragraphs.
    /// </summary>
    public static string FromText(string text)
    {
        var blocks = new JsonArray();
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Trim().Length == 0) continue;

            var (type, level, rest) = line switch
            {
                _ when line.StartsWith("### ") => ("heading", 3, line[4..]),
                _ when line.StartsWith("## ") => ("heading", 2, line[3..]),
                _ when line.StartsWith("# ") => ("heading", 1, line[2..]),
                _ when line.TrimStart().StartsWith("- ") || line.TrimStart().StartsWith("* ") => ("bulleted", 0, line.TrimStart()[2..]),
                _ when NumberedPrefix(line.TrimStart()) is { } length => ("numbered", 0, line.TrimStart()[length..]),
                _ => ("paragraph", 0, line),
            };

            var block = new JsonObject { ["id"] = NewId(), ["type"] = type };
            if (type == "heading") block["props"] = new JsonObject { ["level"] = level };
            block["content"] = new JsonArray(new JsonObject { ["text"] = rest });
            blocks.Add(block);
        }

        return new JsonObject { ["version"] = 1, ["blocks"] = blocks }.ToJsonString();
    }

    /// <summary>The document as plain text, one line per block, with heading and list markers.</summary>
    public static string ToText(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return string.Empty;
        try
        {
            if (JsonNode.Parse(json)?["blocks"] is not JsonArray blocks) return string.Empty;
            var text = new StringBuilder();
            Append(text, blocks, 0);
            return text.ToString().TrimEnd();
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    private static void Append(StringBuilder text, JsonArray blocks, int depth)
    {
        foreach (var block in blocks.OfType<JsonObject>())
        {
            var type = block["type"]?.GetValue<string>();
            var content = string.Concat((block["content"] as JsonArray ?? []).OfType<JsonObject>()
                .Select(inline => inline["text"]?.GetValue<string>() ?? string.Empty));
            var prefix = type switch
            {
                "heading" => new string('#', Math.Clamp(block["props"]?["level"]?.GetValue<int>() ?? 1, 1, 6)) + " ",
                "bulleted" or "todo" => "- ",
                "numbered" => "1. ",
                _ => string.Empty,
            };
            if (content.Length > 0 || prefix.Length > 0)
                text.Append(new string(' ', depth * 2)).Append(prefix).Append(content).Append('\n');
            if (block["children"] is JsonArray children) Append(text, children, depth + 1);
        }
    }

    private static int? NumberedPrefix(string line)
    {
        var dot = line.IndexOf(". ", StringComparison.Ordinal);
        return dot is > 0 and <= 3 && line[..dot].All(char.IsDigit) ? dot + 2 : null;
    }

    private static string NewId() => Guid.NewGuid().ToString("N")[..6];
}
