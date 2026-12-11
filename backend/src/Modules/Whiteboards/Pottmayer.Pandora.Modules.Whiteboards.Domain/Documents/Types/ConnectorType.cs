using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A line between two ends, each attached to an item (<c>{ item, anchor }</c>) or at a free point (<c>{ x, y }</c>).
/// It has no box of its own; <c>waypoints</c> are the bends it passes through (<c>[x1, y1, x2, y2, …]</c>).
/// </summary>
public sealed class ConnectorType : IBoardItemType
{
    public const int MaxWaypoints = 50;

    public static readonly IReadOnlyList<string> Anchors = ["auto", "top", "right", "bottom", "left"];
    public static readonly IReadOnlyList<string> Routings = ["straight", "curved", "elbow"];

    /// <summary>The basic heads, the open ones of UML and BPMN, and crow's feet for ER.</summary>
    public static readonly IReadOnlyList<string> Arrows =
    [
        "none", "arrow", "triangle", "circle", "diamond", "triangle-open", "diamond-open", "circle-open",
        "er-one", "er-zero-one", "er-many", "er-one-many", "er-zero-many",
    ];

    private static readonly string[] Keys = ["from", "to", "routing", "label", "waypoints", "style"];
    private static readonly StyleField[] Style =
    [
        ItemStyle.Stroke, ItemStyle.StrokeWidth, ItemStyle.Dash,
        ItemStyle.OneOf("startArrow", Arrows), ItemStyle.OneOf("endArrow", Arrows),
    ];

    public string Name => "connector";
    public bool HasBox => false;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        foreach (var side in new[] { "from", "to" })
            if (CheckEnd(data[side], item.Id, board) is { } problem) return $"data.{side}: {problem}";
        if (!Json.AbsentOrOneOf(data["routing"], Routings)) return $"data.routing must be {Json.List(Routings)}";
        if (data["label"] is { } label && RichText.Check(label) is { } labelProblem) return $"data.label: {labelProblem}";
        if (data["waypoints"] is { } waypoints && CheckWaypoints(waypoints) is { } bendProblem) return bendProblem;
        return ItemStyle.Check(data["style"], Style);
    }

    public string? CheckParent(BoardItem parent) =>
        parent.Type is GroupType ? null : "a connector's parent can only be a group";

    private static string? CheckEnd(JsonNode? node, string self, BoardCheck board)
    {
        if (node is not JsonObject end) return "must be { item, anchor } or { x, y }";
        if (end["item"] is null)
            return Json.UnknownKey(end, ["x", "y"]) is null && Json.IsNumber(end["x"], out _) && Json.IsNumber(end["y"], out _)
                ? null
                : "must name an item or have numbers x and y";

        if (Json.UnknownKey(end, ["item", "anchor"]) is { } extra) return $"an attached end has no field {extra}";
        var id = Json.AsString(end["item"]);
        if (string.IsNullOrEmpty(id)) return "item must be an item id";
        if (id == self) return "a connector cannot attach to itself";
        if (board.Find(id) is not { } target) return $"item {id} is not on the board";
        if (target.Type is ConnectorType) return $"item {id} is a connector; connectors attach to other items";
        return Json.AbsentOrOneOf(end["anchor"], Anchors) ? null : $"anchor must be {Json.List(Anchors)}";
    }

    private static string? CheckWaypoints(JsonNode node)
    {
        if (node is not JsonArray list || list.Count < 2 || list.Count > MaxWaypoints * 2 || list.Count % 2 != 0
            || list.Any(p => !Json.IsNumber(p, out _)))
            return $"data.waypoints must be an even count of 2 to {MaxWaypoints * 2} numbers";
        return null;
    }
}
