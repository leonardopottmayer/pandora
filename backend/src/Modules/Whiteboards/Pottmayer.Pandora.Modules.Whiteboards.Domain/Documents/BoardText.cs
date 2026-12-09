using System.Text;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// An item's rich text (spec §3, Q2): a subset of Notes' block format. Blocks are paragraphs and list items
/// (<c>bulleted</c>, <c>numbered</c>, sub-items in <c>children</c>); each holds runs <c>{ text, marks? }</c> with Notes'
/// marks. Unknown block types and marks pass, as items of unknown types do, so a newer web loses nothing.
/// </summary>
public static class BoardText
{
    public const int MaxChars = 20_000;
    public const int MaxDepth = 3;

    private static readonly string[] Lists = ["bulleted", "numbered"];
    private static readonly string[] LinkSchemes = ["http", "https", "mailto"];

    /// <summary>An agent's text: a string is plain text (one paragraph per line); an array is the blocks, checked.</summary>
    public static Result<JsonArray> Read(JsonNode? value)
    {
        if (value is JsonValue v && v.TryGetValue<string>(out var plain)) return Result<JsonArray>.Success(FromPlain(plain));
        if (value is not JsonArray blocks)
            return Result<JsonArray>.Failure([BoardErrors.InvalidItem("text must be a string or an array of blocks")]);
        var copy = (JsonArray)blocks.DeepClone();
        var problem = Check(copy);
        return problem is null
            ? Result<JsonArray>.Success(copy)
            : Result<JsonArray>.Failure([BoardErrors.InvalidItem($"text: {problem}")]);
    }

    /// <summary>Plain text as blocks: one paragraph per line, runs without marks.</summary>
    public static JsonArray FromPlain(string text)
    {
        var paragraphs = new JsonArray();
        if (text.Length == 0) return paragraphs;
        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            var content = new JsonArray();
            if (line.Length > 0) content.Add(new JsonObject { ["text"] = line });
            paragraphs.Add(new JsonObject { ["type"] = "paragraph", ["content"] = content });
        }

        return paragraphs;
    }

    /// <summary>The first problem of a text value, or null when it is fine.</summary>
    public static string? Check(JsonNode? text)
    {
        if (text is not JsonArray blocks) return "it must be an array of blocks";
        var chars = 0;
        var problem = CheckBlocks(blocks, 1, ref chars);
        return problem ?? (chars > MaxChars ? $"it is longer than {MaxChars} characters" : null);
    }

    /// <summary>The first problem of a shape's <c>sections</c> (spec Q7 D1): an object of texts by key.</summary>
    public static string? CheckSections(JsonNode? sections)
    {
        if (sections is not JsonObject byKey) return "it must be an object of texts by section";
        foreach (var (key, text) in byKey)
            if (Check(text) is { } problem) return $"{key}: {problem}";
        return null;
    }

    /// <summary>
    /// An agent's sections for a shape: each a string or blocks, and only the keys the shape has. Merged into
    /// <paramref name="into"/> (an empty text removes its section).
    /// </summary>
    public static Error? ReadSections(IReadOnlyDictionary<string, JsonNode> sections, ShapeInfo? shape, JsonObject into)
    {
        foreach (var (key, value) in sections)
        {
            if (shape is null || !shape.SectionKeys.Contains(key))
                return BoardErrors.InvalidItem(shape is { SectionKeys.Count: > 0 }
                    ? $"section {key}: {shape.Name} has the sections {string.Join(", ", shape.SectionKeys)}"
                    : $"section {key}: the shape has no sections besides its text");
            var text = Read(value);
            if (!text.IsSuccess) return text.Errors[0];
            if (text.Value!.Count == 0) into.Remove(key);
            else into[key] = text.Value;
        }

        return null;
    }

    /// <summary>A shape's sections as plain text, one per line as <c>key: text</c>, after its main text.</summary>
    public static string PlainTextWithSections(JsonNode? text, JsonNode? sections)
    {
        var plain = PlainText(text);
        if (sections is not JsonObject byKey || byKey.Count == 0) return plain;
        var lines = string.Join('\n', byKey.Select(s => $"{s.Key}: {PlainText(s.Value).Replace("\n", "; ")}"));
        return plain.Length == 0 ? lines : plain + "\n" + lines;
    }

    /// <summary>The text with list markers (<c>- </c>, <c>1. </c>, two spaces per level), marks dropped.</summary>
    public static string PlainText(JsonNode? text)
    {
        if (text is not JsonArray blocks) return string.Empty;
        var lines = new List<string>();
        AppendPlain(blocks, 0, lines);
        return string.Join('\n', lines);
    }

    private static string? CheckBlocks(JsonArray blocks, int depth, ref int chars)
    {
        foreach (var node in blocks)
        {
            if (node is not JsonObject block) return "every block must be an object";
            var type = BoardDocument.AsString(block["type"]);
            if (string.IsNullOrEmpty(type)) return "every block needs a type";
            if (block["content"] is { } content)
            {
                if (content is not JsonArray runs) return $"a {type} block's content must be an array";
                foreach (var run in runs)
                {
                    var problem = CheckRun(run, ref chars);
                    if (problem is not null) return problem;
                }
            }

            if (block["children"] is not { } children) continue;
            if (type == "paragraph") return "a paragraph has no children; only list items do";
            if (children is not JsonArray nested) return "children must be an array";
            if (depth >= MaxDepth) return $"lists nest at most {MaxDepth} levels";
            var inner = CheckBlocks(nested, depth + 1, ref chars);
            if (inner is not null) return inner;
        }

        return null;
    }

    private static string? CheckRun(JsonNode? node, ref int chars)
    {
        if (node is not JsonObject run || BoardDocument.AsString(run["text"]) is not { } text)
            return "every run must be an object with a string text";
        chars += text.Length;
        if (run["marks"] is null) return null;
        if (run["marks"] is not JsonArray marks) return "marks must be an array";
        foreach (var m in marks)
        {
            if (m is not JsonObject mark || BoardDocument.AsString(mark["type"]) is not { Length: > 0 } type)
                return "every mark needs a type";
            var attrs = mark["attrs"] as JsonObject;
            switch (type)
            {
                case "link" when !IsLink(BoardDocument.AsString(attrs?["href"])):
                    return "a link's attrs.href must be an http, https or mailto address";
                case "color" or "highlight" when !BoardItems.IsColor(BoardDocument.AsString(attrs?["color"])):
                    return $"a {type} mark's attrs.color must be a palette color or #rrggbb";
            }
        }

        return null;
    }

    private static bool IsLink(string? href) =>
        Uri.TryCreate(href, UriKind.Absolute, out var uri) && LinkSchemes.Contains(uri.Scheme);

    private static void AppendPlain(JsonArray blocks, int depth, List<string> lines)
    {
        var number = 0;
        foreach (var block in blocks.OfType<JsonObject>())
        {
            var type = BoardDocument.AsString(block["type"]);
            number = type == "numbered" ? number + 1 : 0;
            var line = new StringBuilder();
            if (Lists.Contains(type)) line.Append(' ', depth * 2).Append(type == "numbered" ? $"{number}. " : "- ");
            if (block["content"] is JsonArray runs)
                foreach (var run in runs) line.Append(BoardDocument.AsString(run?["text"]));
            lines.Add(line.ToString());
            if (block["children"] is JsonArray children) AppendPlain(children, depth + 1, lines);
        }
    }
}
