using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The board document, format version 1:
/// <code>
/// { "version": 1,
///   "board": { "background": "blue" },
///   "items": [ { "id": "a", "type": "sticky", "x": 0, "y": 0, "w": 200, "h": 200, "rotation": 0, "z": 1,
///                "data": { "text": [ … ], "style": { "fill": "yellow" } } } ] }
/// </code>
/// Every item has <c>id</c>, <c>type</c>, <c>z</c> and <c>data</c>; one whose type has a box also has <c>x</c>,
/// <c>y</c>, <c>w</c>, <c>h</c> and <c>rotation</c>; <c>parent</c> and <c>locked</c> are optional. Nothing else sits
/// on the item: a type's own fields live in <c>data</c>, checked by its <see cref="IBoardItemType"/>.
/// </summary>
public static class BoardDocument
{
    public const int FormatVersion = 1;
    public const int MaxItems = 50_000;
    public const int MaxBytes = 10 * 1024 * 1024;

    /// <summary>A board with nothing on it.</summary>
    public const string Empty = """{"version":1,"items":[]}""";

    private static readonly string[] DocumentKeys = ["version", "board", "items"];
    private static readonly string[] CommonKeys = ["id", "type", "z", "parent", "locked", "tree", "link", "layer", "data"];
    private static readonly string[] BoxKeys = ["x", "y", "w", "h", "rotation"];

    /// <summary>Parses and checks a document sent whole (the web's save).</summary>
    public static Result<JsonObject> Parse(string json, BoardItemTypes types)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxBytes) return Fail($"it is larger than {MaxBytes / 1024 / 1024} MB");

        JsonNode? node;
        try { node = JsonNode.Parse(json); }
        catch (JsonException) { return Fail("it is not valid JSON"); }

        if (node is not JsonObject document) return Fail("it is not a JSON object");
        return Check(document, types) is { } problem ? Result<JsonObject>.Failure([problem]) : Result<JsonObject>.Success(document);
    }

    /// <summary>The first problem of the document, or null when it is valid.</summary>
    public static Error? Check(JsonObject document, BoardItemTypes types)
    {
        // ponytail: one format version; when a second one comes, upgrade older documents here before checking.
        if (!Json.IsNumber(document["version"], out var version) || version != FormatVersion)
            return Invalid($"version must be {FormatVersion}");
        if (Json.UnknownKey(document, DocumentKeys) is { } extra) return Invalid($"the document has no field {extra}");
        if (document["items"] is not JsonArray items) return Invalid("items must be an array");
        if (items.Count > MaxItems) return Invalid($"it has more than {MaxItems} items");
        if (BoardSettings.Check(document["board"]) is { } boardProblem) return Invalid(boardProblem);

        var byId = new Dictionary<string, BoardItem>(StringComparer.Ordinal);
        for (var i = 0; i < items.Count; i++)
        {
            var read = Read(items[i], i, types);
            if (read.Problem is not null) return Invalid($"items[{i}]: {read.Problem}");
            if (!byId.TryAdd(read.Item!.Id, read.Item)) return Invalid($"items[{i}]: the id {read.Item.Id} is repeated");
        }

        var board = new BoardCheck(byId);
        var layers = BoardSettings.LayerIds(document["board"]);
        foreach (var item in byId.Values)
        {
            if (item.Node["layer"] is { } layer && (Json.AsString(layer) is not { } layerId || !layers.Contains(layerId)))
                return Invalid($"{Name(item)}: layer must name one of board.layers");
            if (CheckParent(item, board) is { } parentProblem) return Invalid($"{Name(item)}: {parentProblem}");
            if (item.Type.Check(item, board) is { } problem) return Invalid($"{Name(item)}: {problem}");
        }
        if (BoardTrees.Check(byId.Values, board) is { } treeProblem) return Invalid(treeProblem);

        return null;
    }

    public static int ItemCount(JsonObject document) => document["items"] is JsonArray items ? items.Count : 0;

    /// <summary>The item count of a document already stored, so already checked.</summary>
    public static int ItemCount(string document) => JsonNode.Parse(document) is JsonObject parsed ? ItemCount(parsed) : 0;

    public static string Serialize(JsonObject document) => document.ToJsonString();

    private static (BoardItem? Item, string? Problem) Read(JsonNode? node, int index, BoardItemTypes types)
    {
        if (node is not JsonObject item) return (null, "an item must be an object");
        var id = Json.AsString(item["id"]);
        if (string.IsNullOrEmpty(id)) return (null, "id must be a non-empty string");
        var typeName = Json.AsString(item["type"]);
        if (types.Find(typeName) is not { } type)
            return (null, $"type must be {Json.List([.. types.Names.Order()])}");

        var allowed = type.HasBox ? [.. CommonKeys, .. BoxKeys] : CommonKeys;
        if (Json.UnknownKey(item, allowed) is { } extra)
            return (null, type.HasBox || !BoxKeys.Contains(extra)
                ? $"an item has no field {extra}; a {type.Name}'s own fields go in data"
                : $"a {type.Name} has no {extra}: it has no box of its own");
        if (!Json.IsNumber(item["z"], out var z)) return (null, "z must be a number");
        if (item["data"] is not JsonObject data) return (null, "data must be an object");
        if (item["locked"] is { } locked && !Json.IsBool(locked)) return (null, "locked must be true or false");
        if (item["link"] is { } link && !IsItemLink(Json.AsString(link)))
            return (null, $"link must be an http, https or mailto address or item:<id>, up to {MaxLink} characters");
        var parent = item["parent"] is { } p ? Json.AsString(p) : null;
        if (item["parent"] is not null && string.IsNullOrEmpty(parent)) return (null, "parent must be an item id");

        ItemBox? box = null;
        if (type.HasBox)
        {
            if (!Json.IsNumber(item["x"], out var x) || !Json.IsNumber(item["y"], out var y)) return (null, "x and y must be numbers");
            if (!Json.IsNumber(item["w"], out var w) || w <= 0 || !Json.IsNumber(item["h"], out var h) || h <= 0)
                return (null, "w and h must be positive numbers");
            if (!Json.IsNumber(item["rotation"], out var rotation) || rotation < 0 || rotation >= 360)
                return (null, "rotation must be a number from 0 up to 360");
            box = new ItemBox(x, y, w, h, rotation);
        }

        return (new BoardItem(index, id, type, z, box, parent, item["locked"]?.GetValue<bool>() == true, data, item), null);
    }

    /// <summary>The longest <c>link</c> an item carries.</summary>
    public const int MaxLink = 2000;

    /// <summary>An item's link: a web or mail address, or <c>item:&lt;id&gt;</c> for another item of the board.</summary>
    private static bool IsItemLink(string? link) =>
        link is { Length: > 0 and <= MaxLink } && (link.StartsWith("item:", StringComparison.Ordinal) ? link.Length > 5 : RichText.IsLink(link));

    private static string? CheckParent(BoardItem item, BoardCheck board)
    {
        if (item.Parent is null) return null;
        if (board.Find(item.Parent) is not { } parent) return $"parent {item.Parent} is not on the board";
        if (!parent.Type.HoldsItems) return $"parent {item.Parent} is a {parent.Type.Name}, which holds no items";
        if (item.Type.CheckParent(parent) is { } problem) return problem;

        // Walking up from the item must end; a cycle would walk forever.
        var seen = new HashSet<string>(StringComparer.Ordinal) { item.Id };
        for (var up = item.Parent; up is not null; up = board.Find(up)?.Parent)
            if (!seen.Add(up)) return "its parents form a cycle";
        return null;
    }

    private static string Name(BoardItem item) => $"items[{item.Index}] ({item.Type.Name} {item.Id})";

    private static Error Invalid(string problem) => BoardErrors.InvalidDocument(problem);

    private static Result<JsonObject> Fail(string problem) => Result<JsonObject>.Failure([Invalid(problem)]);
}
