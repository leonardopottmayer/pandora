using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>An item to add: a sticky note or a shape, with plain text.</summary>
public sealed record NewBoardItem(
    string Type, string? Shape, double X, double Y, double? W, double? H, string? Text, string? Fill, string? Stroke);

/// <summary>Fields to change on one item; null leaves a field as it is.</summary>
public sealed record BoardItemChange(
    string Id, double? X, double? Y, double? W, double? H, double? Rotation, string? Text, string? Fill, string? Stroke,
    string? Shape);

/// <summary>
/// Item-level edits of a board document, for agents (the web saves whole documents). Each edit touches only the
/// fields it names, so whatever else an item holds, known or not, stays as it was.
/// </summary>
public static partial class BoardItems
{
    public const string Sticky = "sticky";
    public const string Shape = "shape";

    /// <summary>The colors a board names; the web maps each to the theme. A <c>#rrggbb</c> hex is allowed too.</summary>
    public static readonly IReadOnlyList<string> Palette =
        ["white", "gray", "black", "yellow", "orange", "red", "pink", "purple", "blue", "cyan", "green", "lime"];

    /// <summary>The basic shapes every board knows (spec Q1); other libraries come later.</summary>
    public static readonly IReadOnlyList<string> BasicShapes =
        ["basic.rectangle", "basic.rounded", "basic.ellipse", "basic.diamond", "basic.triangle"];

    /// <summary>Adds the items on top of the others and returns their new ids.</summary>
    public static Result<IReadOnlyList<string>> Add(JsonObject document, IReadOnlyList<NewBoardItem> newItems)
    {
        var items = BoardDocument.Items(document);
        var z = TopZ(items);
        var ids = new List<string>(newItems.Count);
        foreach (var n in newItems)
        {
            if (n.Type is not (Sticky or Shape)) return Fail<IReadOnlyList<string>>($"type {n.Type} must be sticky or shape");
            var sticky = n.Type == Sticky;
            if (sticky && n.Shape is not null) return Fail<IReadOnlyList<string>>("a sticky note has no shape");
            if (sticky && n.Stroke is not null) return Fail<IReadOnlyList<string>>("a sticky note has no stroke");

            var style = new JsonObject
            {
                ["fill"] = n.Fill ?? (sticky ? "yellow" : "white"),
            };
            if (!sticky) style["stroke"] = n.Stroke ?? "gray";
            style["fontSize"] = "m";

            var item = new JsonObject
            {
                ["id"] = Guid.CreateVersion7().ToString(),
                ["type"] = n.Type,
                ["x"] = n.X,
                ["y"] = n.Y,
                ["w"] = n.W ?? (sticky ? 200 : 160),
                ["h"] = n.H ?? (sticky ? 200 : 100),
                ["rotation"] = 0,
                ["z"] = ++z,
                ["style"] = style,
                ["text"] = RichText(n.Text ?? string.Empty),
            };
            if (!sticky) item["shape"] = n.Shape ?? "basic.rectangle";

            var problem = CheckKnownFields(item);
            if (problem is not null) return Result<IReadOnlyList<string>>.Failure([problem]);
            items.Add(item);
            ids.Add(item["id"]!.GetValue<string>());
        }

        return Result<IReadOnlyList<string>>.Success(ids);
    }

    public static Error? Update(JsonObject document, IReadOnlyList<BoardItemChange> changes)
    {
        var byId = ById(document);
        foreach (var c in changes)
        {
            if (!byId.TryGetValue(c.Id, out var item)) return BoardErrors.ItemNotFound(c.Id);
            var type = BoardDocument.AsString(item["type"]);
            if (c.Shape is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} is not a shape");
            if (c.Stroke is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} has no stroke");

            if (c.X is { } x) item["x"] = x;
            if (c.Y is { } y) item["y"] = y;
            if (c.W is { } w) item["w"] = w;
            if (c.H is { } h) item["h"] = h;
            if (c.Rotation is { } r) item["rotation"] = ((r % 360) + 360) % 360;
            if (c.Text is not null) item["text"] = RichText(c.Text);
            if (c.Shape is not null) item["shape"] = c.Shape;
            if (c.Fill is not null || c.Stroke is not null)
            {
                if (item["style"] is not JsonObject style) item["style"] = style = new JsonObject();
                if (c.Fill is not null) style["fill"] = c.Fill;
                if (c.Stroke is not null) style["stroke"] = c.Stroke;
            }

            var problem = CheckKnownFields(item);
            if (problem is not null) return problem;
        }

        return null;
    }

    public static Error? Delete(JsonObject document, IReadOnlyList<string> ids)
    {
        var items = BoardDocument.Items(document);
        var byId = ById(document);
        foreach (var id in ids)
        {
            if (!byId.Remove(id, out var item)) return BoardErrors.ItemNotFound(id);
            items.Remove(item);
        }

        return null;
    }

    /// <summary>Plain text as the rich-text format (spec §4): one paragraph per line, runs without marks.</summary>
    public static JsonArray RichText(string text)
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

    /// <summary>The text of a rich-text value, paragraphs joined with line breaks, marks dropped.</summary>
    public static string PlainText(JsonNode? richText)
    {
        if (richText is not JsonArray paragraphs) return string.Empty;
        return string.Join('\n', paragraphs.Select(p => p?["content"] is JsonArray runs
            ? string.Concat(runs.Select(run => BoardDocument.AsString(run?["text"]) ?? string.Empty))
            : string.Empty));
    }

    private static Error? CheckKnownFields(JsonObject item)
    {
        var id = BoardDocument.AsString(item["id"]);
        foreach (var field in new[] { "w", "h" })
            if (!BoardDocument.IsNumber(item[field], out var size) || size <= 0)
                return BoardErrors.InvalidItem($"{id}: {field} must be positive");
        if (item["style"] is JsonObject style)
            foreach (var field in new[] { "fill", "stroke" })
                if (style[field] is { } color && !IsColor(BoardDocument.AsString(color)))
                    return BoardErrors.InvalidItem($"{id}: {field} must be a palette color or #rrggbb");
        if (item["shape"] is { } shape && !ShapeName().IsMatch(BoardDocument.AsString(shape) ?? string.Empty))
            return BoardErrors.InvalidItem($"{id}: shape must be library.name, as basic.rectangle");
        return null;
    }

    private static bool IsColor(string? color) => color is not null && (Palette.Contains(color) || HexColor().IsMatch(color));

    private static double TopZ(JsonArray items) =>
        items.Select(i => BoardDocument.IsNumber(i?["z"], out var z) ? z : 0).DefaultIfEmpty(0).Max();

    private static Dictionary<string, JsonObject> ById(JsonObject document) =>
        BoardDocument.Items(document).OfType<JsonObject>()
            .ToDictionary(i => BoardDocument.AsString(i["id"]) ?? string.Empty, StringComparer.Ordinal);

    private static Result<T> Fail<T>(string problem) => Result<T>.Failure([BoardErrors.InvalidItem(problem)]);

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();

    [GeneratedRegex("^[a-z0-9-]+\\.[a-z0-9-]+$")]
    private static partial Regex ShapeName();
}
