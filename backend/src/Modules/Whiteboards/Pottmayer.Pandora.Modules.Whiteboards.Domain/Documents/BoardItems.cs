using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// An item to add: a sticky note, a shape or a connector. Text (and a connector's label) is a plain string or rich-text
/// blocks (<see cref="BoardText"/>). <paramref name="Key"/> names the item within one add call, so a connector of the
/// same call can attach to it before it has an id.
/// </summary>
public sealed record NewBoardItem(
    string Type, string? Shape = null, double? X = null, double? Y = null, double? W = null, double? H = null,
    JsonNode? Text = null, string? Fill = null, string? Stroke = null, string? Align = null, string? Key = null,
    ConnectorEnd? From = null, ConnectorEnd? To = null, string? Routing = null, JsonNode? Label = null,
    string? StrokeWidth = null, string? Dash = null, string? StartArrow = null, string? EndArrow = null);

/// <summary>Fields to change on one item; null leaves a field as it is.</summary>
public sealed record BoardItemChange(
    string Id, double? X = null, double? Y = null, double? W = null, double? H = null, double? Rotation = null,
    JsonNode? Text = null, string? Fill = null, string? Stroke = null, string? Shape = null, string? Align = null,
    ConnectorEnd? From = null, ConnectorEnd? To = null, string? Routing = null, JsonNode? Label = null,
    string? StrokeWidth = null, string? Dash = null, string? StartArrow = null, string? EndArrow = null);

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

    /// <summary>How text lines up in its item.</summary>
    public static readonly IReadOnlyList<string> Alignments = ["left", "center", "right"];

    /// <summary>The basic shapes every board knows (spec Q1); other libraries come later.</summary>
    public static readonly IReadOnlyList<string> BasicShapes =
        ["basic.rectangle", "basic.rounded", "basic.ellipse", "basic.diamond", "basic.triangle"];

    /// <summary>Adds the items on top of the others and returns their new ids, in the order sent.</summary>
    public static Result<IReadOnlyList<string>> Add(JsonObject document, IReadOnlyList<NewBoardItem> newItems)
    {
        var items = BoardDocument.Items(document);
        var z = TopZ(items);
        // Ids first, so a connector can name an item of the same call by its key, wherever it comes in the list.
        var ids = newItems.Select(_ => Guid.CreateVersion7().ToString()).ToList();
        var keys = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var i = 0; i < newItems.Count; i++)
        {
            if (newItems[i].Key is not { } key) continue;
            if (string.IsNullOrWhiteSpace(key) || !keys.TryAdd(key, ids[i]))
                return Fail<IReadOnlyList<string>>($"key {key} must be non-empty and used once per call");
        }

        for (var i = 0; i < newItems.Count; i++)
        {
            var n = newItems[i];
            var built = n.Type == BoardConnectors.Type ? NewConnector(n, ids[i], ++z, keys) : NewBox(n, ids[i], ++z);
            if (!built.IsSuccess) return Result<IReadOnlyList<string>>.Failure(built.Errors);
            var item = built.Value!;
            var problem = CheckKnownFields(item);
            if (problem is not null) return Result<IReadOnlyList<string>>.Failure([problem]);
            items.Add(item);
        }

        return Result<IReadOnlyList<string>>.Success(ids);
    }

    private static Result<JsonObject> NewBox(NewBoardItem n, string id, double z)
    {
        if (n.Type is not (Sticky or Shape))
            return Fail<JsonObject>($"type {n.Type} must be sticky, shape or connector");
        if (n.From is not null || n.To is not null || n.Routing is not null || n.Label is not null || n.StrokeWidth is not null
            || n.Dash is not null || n.StartArrow is not null || n.EndArrow is not null)
            return Fail<JsonObject>("from, to, routing, label, strokeWidth, dash and arrows are for connectors");
        if (n.X is not { } x || n.Y is not { } y) return Fail<JsonObject>($"a {n.Type} needs x and y");
        var sticky = n.Type == Sticky;
        if (sticky && n.Shape is not null) return Fail<JsonObject>("a sticky note has no shape");
        if (sticky && n.Stroke is not null) return Fail<JsonObject>("a sticky note has no stroke");

        var style = new JsonObject { ["fill"] = n.Fill ?? (sticky ? "yellow" : "white") };
        if (!sticky) style["stroke"] = n.Stroke ?? "gray";
        style["fontSize"] = "m";
        if (n.Align is not null) style["align"] = n.Align;
        var text = n.Text is null ? Result<JsonArray>.Success([]) : BoardText.Read(n.Text);
        if (!text.IsSuccess) return Result<JsonObject>.Failure(text.Errors);

        var item = new JsonObject
        {
            ["id"] = id,
            ["type"] = n.Type,
            ["x"] = x,
            ["y"] = y,
            ["w"] = n.W ?? (sticky ? 200 : 160),
            ["h"] = n.H ?? (sticky ? 200 : 100),
            ["rotation"] = 0,
            ["z"] = z,
            ["style"] = style,
            ["text"] = text.Value,
        };
        if (!sticky) item["shape"] = n.Shape ?? "basic.rectangle";
        return Result<JsonObject>.Success(item);
    }

    private static Result<JsonObject> NewConnector(NewBoardItem n, string id, double z, Dictionary<string, string> keys)
    {
        if (n.X is not null || n.Y is not null || n.W is not null || n.H is not null)
            return Fail<JsonObject>("a connector has no x, y, w or h: its ends place it");
        if (n.Shape is not null || n.Fill is not null || n.Text is not null || n.Align is not null)
            return Fail<JsonObject>("a connector has no shape, fill, text or align; its text is its label");
        if (n.From is null || n.To is null) return Fail<JsonObject>("a connector needs from and to");

        var item = new JsonObject
        {
            ["id"] = id,
            ["type"] = BoardConnectors.Type,
            ["z"] = z,
            ["from"] = End(n.From, keys),
            ["to"] = End(n.To, keys),
            ["routing"] = n.Routing ?? "straight",
            ["style"] = new JsonObject
            {
                ["stroke"] = n.Stroke ?? "gray",
                ["strokeWidth"] = n.StrokeWidth ?? "m",
                ["dash"] = n.Dash ?? "solid",
                ["startArrow"] = n.StartArrow ?? "none",
                ["endArrow"] = n.EndArrow ?? "triangle",
            },
        };
        if (n.Label is not null)
        {
            var label = BoardText.Read(n.Label);
            if (!label.IsSuccess) return Result<JsonObject>.Failure(label.Errors);
            item["label"] = label.Value;
        }

        return Result<JsonObject>.Success(item);
    }

    /// <summary>An end as stored, a key of the call turned into the item's id.</summary>
    private static JsonObject End(ConnectorEnd end, IReadOnlyDictionary<string, string>? keys = null) =>
        BoardConnectors.EndNode(end.Item is { } key && keys?.TryGetValue(key, out var id) == true ? end with { Item = id } : end);

    public static Error? Update(JsonObject document, IReadOnlyList<BoardItemChange> changes)
    {
        var byId = ById(document);
        foreach (var c in changes)
        {
            if (!byId.TryGetValue(c.Id, out var item)) return BoardErrors.ItemNotFound(c.Id);
            var problem = BoardConnectors.IsConnector(item) ? UpdateConnector(item, c) : UpdateBox(item, c);
            if (problem is not null) return problem;
            problem = CheckKnownFields(item);
            if (problem is not null) return problem;
        }

        return null;
    }

    private static Error? UpdateBox(JsonObject item, BoardItemChange c)
    {
        var type = BoardDocument.AsString(item["type"]);
        if (c.From is not null || c.To is not null || c.Routing is not null || c.Label is not null || c.StrokeWidth is not null
            || c.Dash is not null || c.StartArrow is not null || c.EndArrow is not null)
            return BoardErrors.InvalidItem($"{c.Id} is not a connector");
        if (c.Shape is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} is not a shape");
        if (c.Stroke is not null && type != Shape) return BoardErrors.InvalidItem($"{c.Id} has no stroke");

        if (c.X is { } x) item["x"] = x;
        if (c.Y is { } y) item["y"] = y;
        if (c.W is { } w) item["w"] = w;
        if (c.H is { } h) item["h"] = h;
        if (c.Rotation is { } r) item["rotation"] = ((r % 360) + 360) % 360;
        if (c.Text is not null)
        {
            var text = BoardText.Read(c.Text);
            if (!text.IsSuccess) return text.Errors[0];
            item["text"] = text.Value;
        }

        if (c.Shape is not null) item["shape"] = c.Shape;
        SetStyle(item, ("fill", c.Fill), ("stroke", c.Stroke), ("align", c.Align));
        return null;
    }

    private static Error? UpdateConnector(JsonObject item, BoardItemChange c)
    {
        if (c.X is not null || c.Y is not null || c.W is not null || c.H is not null || c.Rotation is not null
            || c.Text is not null || c.Fill is not null || c.Shape is not null || c.Align is not null)
            return BoardErrors.InvalidItem($"{c.Id} is a connector: change its from, to, routing, label or line");

        if (c.From is not null) item["from"] = End(c.From);
        if (c.To is not null) item["to"] = End(c.To);
        if (c.Routing is not null) item["routing"] = c.Routing;
        if (c.Label is not null)
        {
            var label = BoardText.Read(c.Label);
            if (!label.IsSuccess) return label.Errors[0];
            if (label.Value.Count == 0) item.Remove("label");
            else item["label"] = label.Value;
        }

        SetStyle(item, ("stroke", c.Stroke), ("strokeWidth", c.StrokeWidth), ("dash", c.Dash),
            ("startArrow", c.StartArrow), ("endArrow", c.EndArrow));
        return null;
    }

    private static void SetStyle(JsonObject item, params (string Field, string? Value)[] fields)
    {
        if (fields.All(f => f.Value is null)) return;
        if (item["style"] is not JsonObject style) item["style"] = style = new JsonObject();
        foreach (var (field, value) in fields)
            if (value is not null) style[field] = value;
    }

    /// <summary>Removes the items, and the connectors attached to any of them (spec Q3 D3); returns every id removed.</summary>
    public static Result<IReadOnlyList<string>> Delete(JsonObject document, IReadOnlyList<string> ids)
    {
        var items = BoardDocument.Items(document);
        var byId = ById(document);
        foreach (var id in ids)
            if (!byId.ContainsKey(id)) return Result<IReadOnlyList<string>>.Failure([BoardErrors.ItemNotFound(id)]);

        var gone = new HashSet<string>(ids, StringComparer.Ordinal);
        foreach (var (id, item) in byId)
            if (BoardConnectors.IsConnector(item) && (AttachedTo(item["from"], gone) || AttachedTo(item["to"], gone)))
                gone.Add(id);
        foreach (var id in gone) items.Remove(byId[id]);
        return Result<IReadOnlyList<string>>.Success([.. gone]);
    }

    private static bool AttachedTo(JsonNode? end, HashSet<string> ids) =>
        BoardDocument.AsString(end?["item"]) is { } id && ids.Contains(id);

    private static Error? CheckKnownFields(JsonObject item)
    {
        var id = BoardDocument.AsString(item["id"]);
        foreach (var field in BoardConnectors.IsConnector(item) ? Array.Empty<string>() : ["w", "h"])
            if (!BoardDocument.IsNumber(item[field], out var size) || size <= 0)
                return BoardErrors.InvalidItem($"{id}: {field} must be positive");
        if (item["style"] is JsonObject style)
            foreach (var field in new[] { "fill", "stroke" })
                if (style[field] is { } color && !IsColor(BoardDocument.AsString(color)))
                    return BoardErrors.InvalidItem($"{id}: {field} must be a palette color or #rrggbb");
        if (item["style"]?["align"] is { } align && !Alignments.Contains(BoardDocument.AsString(align)))
            return BoardErrors.InvalidItem($"{id}: align must be left, center or right");
        if (item["shape"] is { } shape && !ShapeName().IsMatch(BoardDocument.AsString(shape) ?? string.Empty))
            return BoardErrors.InvalidItem($"{id}: shape must be library.name, as basic.rectangle");
        return null;
    }

    public static bool IsColor(string? color) => color is not null && (Palette.Contains(color) || HexColor().IsMatch(color));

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
