using System.Text;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// An item's rich text: a subset of Notes' block format. Blocks are paragraphs and list items (<c>bulleted</c>,
/// <c>numbered</c>, sub-items in <c>children</c>); each holds runs <c>{ text, marks? }</c>. Marks: bold, italic,
/// underline, strike, code, link (<c>attrs.href</c>), color and highlight (<c>attrs.color</c>).
/// </summary>
public static class RichText
{
    public const int MaxChars = 20_000;
    public const int MaxDepth = 3;

    public static readonly IReadOnlyList<string> BlockTypes = ["paragraph", "bulleted", "numbered"];
    public static readonly IReadOnlyList<string> Marks = ["bold", "italic", "underline", "strike", "code", "link", "color", "highlight"];

    private static readonly string[] LinkSchemes = ["http", "https", "mailto"];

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
            if (Json.UnknownKey(block, ["type", "content", "children"]) is { } extra) return $"a block has no field {extra}";
            var type = Json.AsString(block["type"]);
            if (!BlockTypes.Contains(type)) return $"a block's type must be {Json.List(BlockTypes)}";
            if (block["content"] is { } content)
            {
                if (content is not JsonArray runs) return $"a {type} block's content must be an array";
                foreach (var run in runs)
                    if (CheckRun(run, ref chars) is { } problem) return problem;
            }

            if (block["children"] is not { } children) continue;
            if (type == "paragraph") return "a paragraph has no children; only list items do";
            if (children is not JsonArray nested) return "children must be an array";
            if (depth >= MaxDepth) return $"lists nest at most {MaxDepth} levels";
            if (CheckBlocks(nested, depth + 1, ref chars) is { } inner) return inner;
        }

        return null;
    }

    private static string? CheckRun(JsonNode? node, ref int chars)
    {
        if (node is not JsonObject run || Json.AsString(run["text"]) is not { } text)
            return "every run must be an object with a string text";
        if (Json.UnknownKey(run, ["text", "marks"]) is { } extra) return $"a run has no field {extra}";
        chars += text.Length;
        if (run["marks"] is null) return null;
        if (run["marks"] is not JsonArray marks) return "marks must be an array";
        foreach (var m in marks)
        {
            if (m is not JsonObject mark || !Marks.Contains(Json.AsString(mark["type"])))
                return $"a mark's type must be {Json.List(Marks)}";
            var type = Json.AsString(mark["type"]);
            var attrs = mark["attrs"] as JsonObject;
            switch (type)
            {
                case "link" when !IsLink(Json.AsString(attrs?["href"])):
                    return "a link's attrs.href must be an http, https or mailto address";
                case "color" or "highlight" when !BoardColors.IsColor(Json.AsString(attrs?["color"])):
                    return $"a {type} mark's attrs.color must be a palette color or #rrggbb";
            }
        }

        return null;
    }

    internal static bool IsLink(string? href) =>
        Uri.TryCreate(href, UriKind.Absolute, out var uri) && LinkSchemes.Contains(uri.Scheme);

    private static void AppendPlain(JsonArray blocks, int depth, List<string> lines)
    {
        var number = 0;
        foreach (var block in blocks.OfType<JsonObject>())
        {
            var type = Json.AsString(block["type"]);
            number = type == "numbered" ? number + 1 : 0;
            var line = new StringBuilder();
            if (type is "bulleted" or "numbered") line.Append(' ', depth * 2).Append(type == "numbered" ? $"{number}. " : "- ");
            if (block["content"] is JsonArray runs)
                foreach (var run in runs) line.Append(Json.AsString(run?["text"]));
            lines.Add(line.ToString());
            if (block["children"] is JsonArray children) AppendPlain(children, depth + 1, lines);
        }
    }
}
