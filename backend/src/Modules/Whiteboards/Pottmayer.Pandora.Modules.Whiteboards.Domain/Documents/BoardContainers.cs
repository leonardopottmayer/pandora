using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>A swimlane's lane: its title and its share of the pool (sizes are relative to each other).</summary>
public sealed record SwimlaneLane(string? Title = null, double? Size = null);

/// <summary>
/// Frames, swimlanes and groups (spec Q4, Q7 D2): items that hold others. Membership is a <c>parent</c> field on the
/// member (Q4 D1), positions stay in board coordinates (D2). A frame is a titled box that never has a parent; a
/// swimlane is a titled pool of lanes whose parent can only be a frame; a group has no box of its own (its members make
/// it) and needs at least one member. A connector's parent can only be a group.
/// </summary>
public static class BoardContainers
{
    public const string Frame = "frame";
    public const string Swimlane = "swimlane";
    public const string Group = "group";
    public const int MaxTitleLength = 200;
    public const int MaxLanes = 20;

    public static readonly IReadOnlyList<string> Directions = ["horizontal", "vertical"];

    public static bool IsFrame(JsonObject item) => BoardDocument.AsString(item["type"]) == Frame;

    public static bool IsSwimlane(JsonObject item) => BoardDocument.AsString(item["type"]) == Swimlane;

    public static bool IsGroup(JsonObject item) => BoardDocument.AsString(item["type"]) == Group;

    /// <summary>A container with a box of its own, which carries what it holds when it moves.</summary>
    public static bool HasBox(JsonObject item) => IsFrame(item) || IsSwimlane(item);

    /// <summary>A swimlane's own fields: no rotation, a short title, a direction, its lanes and a fill.</summary>
    public static string? CheckSwimlane(JsonObject pool)
    {
        if (!BoardDocument.IsNumber(pool["rotation"], out var rotation) || rotation != 0) return "a swimlane is not rotated";
        if (CheckTitle(pool["title"]) is { } titleProblem) return titleProblem;
        if (pool["direction"] is { } direction && !Directions.Contains(BoardDocument.AsString(direction)))
            return "direction must be horizontal or vertical";
        if (pool["lanes"] is not JsonArray { Count: > 0 and <= MaxLanes } lanes)
            return $"lanes must be a list of 1 to {MaxLanes} lanes";
        foreach (var lane in lanes)
        {
            if (lane is not JsonObject l) return "every lane must be { title, size }";
            if (CheckTitle(l["title"]) is { } laneProblem) return $"lane {laneProblem}";
            if (!BoardDocument.IsNumber(l["size"], out var size) || size <= 0) return "every lane's size must be positive";
        }

        return pool["style"]?["fill"] is { } fill && !BoardItems.IsColor(BoardDocument.AsString(fill))
            ? "fill must be a palette color or #rrggbb"
            : null;
    }

    /// <summary>Lanes as stored: titles kept, sizes given or 1 each.</summary>
    public static JsonArray LanesNode(IReadOnlyList<SwimlaneLane> lanes) =>
        new([.. lanes.Select(l => (JsonNode)new JsonObject { ["title"] = l.Title ?? string.Empty, ["size"] = l.Size ?? 1 })]);

    private static string? CheckTitle(JsonNode? title) =>
        title is not null && (BoardDocument.AsString(title) is not { } text || text.Length > MaxTitleLength)
            ? $"title must be a string of at most {MaxTitleLength} characters"
            : null;

    /// <summary>A frame's own fields: no rotation, a short title, a fill that may be none, a numeric order.</summary>
    public static string? CheckFrame(JsonObject frame)
    {
        if (!BoardDocument.IsNumber(frame["rotation"], out var rotation) || rotation != 0) return "a frame is not rotated";
        if (CheckTitle(frame["title"]) is { } titleProblem) return titleProblem;
        if (frame["style"]?["fill"] is { } fill && BoardDocument.AsString(fill) is var color && color != "none"
            && !BoardItems.IsColor(color))
            return "fill must be a palette color, #rrggbb or none";
        if (frame["order"] is { } order && !BoardDocument.IsNumber(order, out _)) return "order must be a number";
        return null;
    }

    /// <summary>
    /// The first problem with the document's <c>parent</c> fields, or null. <paramref name="items"/> holds every item
    /// by id.
    /// </summary>
    public static string? CheckParents(IReadOnlyDictionary<string, JsonObject> items)
    {
        var withMembers = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (id, item) in items)
        {
            if (item["parent"] is not { } node) continue;
            var parentId = BoardDocument.AsString(node);
            if (string.IsNullOrEmpty(parentId)) return $"{id}: parent must be an item id";
            if (!items.TryGetValue(parentId, out var parent)) return $"{id}: parent {parentId} is not on the board";
            if (IsFrame(item)) return $"{id}: a frame has no parent";
            if (!HasBox(parent) && !IsGroup(parent)) return $"{id}: parent {parentId} is not a frame, a swimlane or a group";
            if (IsSwimlane(item) && !IsFrame(parent)) return $"{id}: a swimlane's parent can only be a frame";
            if (BoardConnectors.IsConnector(item) && !IsGroup(parent))
                return $"{id}: a connector's parent can only be a group";
            withMembers.Add(parentId);
        }

        foreach (var (id, item) in items)
        {
            if (IsGroup(item) && !withMembers.Contains(id)) return $"{id}: a group needs at least one member";
            // Walking up from each item must end; a cycle would walk forever.
            var seen = new HashSet<string>(StringComparer.Ordinal) { id };
            for (var up = ParentOf(item); up is not null; up = items.TryGetValue(up, out var next) ? ParentOf(next) : null)
                if (!seen.Add(up)) return $"{id}: its parents form a cycle";
        }

        return null;
    }

    public static string? ParentOf(JsonObject item) => BoardDocument.AsString(item["parent"]);

    /// <summary>Every item inside the given ones, at any depth (not the given ones themselves).</summary>
    public static HashSet<string> Descendants(IReadOnlyDictionary<string, JsonObject> items, IEnumerable<string> ids)
    {
        var members = items.Values
            .Where(i => ParentOf(i) is not null)
            .GroupBy(i => ParentOf(i)!, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(i => BoardDocument.AsString(i["id"])!).ToList(), StringComparer.Ordinal);
        var found = new HashSet<string>(StringComparer.Ordinal);
        var stack = new Stack<string>(ids);
        while (stack.Count > 0)
            if (members.TryGetValue(stack.Pop(), out var list))
                foreach (var member in list)
                    if (found.Add(member)) stack.Push(member);
        return found;
    }
}
