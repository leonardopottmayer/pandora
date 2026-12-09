using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>One end of a connector: an item (by id, or by a key of the same add call) with an anchor, or a free point.</summary>
public sealed record ConnectorEnd(string? Item = null, string? Anchor = null, double? X = null, double? Y = null);

/// <summary>
/// Connectors (spec Q3): items with no position or size of their own, drawn between two ends. Each end is attached to
/// another item (<c>{ item, anchor }</c>) or a free point (<c>{ x, y }</c>).
/// </summary>
public static class BoardConnectors
{
    public const string Type = "connector";

    public static readonly IReadOnlyList<string> Anchors = ["auto", "top", "right", "bottom", "left"];
    public static readonly IReadOnlyList<string> Routings = ["straight", "curved", "elbow"];
    /// <summary>
    /// Connector ends: the basic heads, the open ones of UML and BPMN (Q7) and crow's feet for ER (one, zero or one,
    /// many, one or many, zero or many).
    /// </summary>
    public static readonly IReadOnlyList<string> Arrows =
    [
        "none", "arrow", "triangle", "circle", "diamond", "triangle-open", "diamond-open", "circle-open",
        "er-one", "er-zero-one", "er-many", "er-one-many", "er-zero-many",
    ];
    public static readonly IReadOnlyList<string> Widths = ["s", "m", "l"];
    public static readonly IReadOnlyList<string> Dashes = ["solid", "dashed", "dotted"];

    /// <summary>The most bends a connector holds (W2 D2).</summary>
    public const int MaxWaypoints = 50;

    public static bool IsConnector(JsonObject item) => BoardDocument.AsString(item["type"]) == Type;

    /// <summary>An end as stored.</summary>
    public static JsonObject EndNode(ConnectorEnd end) => end.Item is not null
        ? new JsonObject { ["item"] = end.Item, ["anchor"] = end.Anchor ?? "auto" }
        : new JsonObject { ["x"] = end.X, ["y"] = end.Y };

    /// <summary>The first problem of a connector, or null. <paramref name="types"/> holds every item's type by id.</summary>
    public static string? Check(JsonObject item, IReadOnlyDictionary<string, string> types)
    {
        var id = BoardDocument.AsString(item["id"]);
        foreach (var side in new[] { "from", "to" })
            if (CheckEnd(item[side], id, types) is { } problem) return $"{side}: {problem}";

        if (!OneOf(item["routing"], Routings)) return "routing must be straight, curved or elbow";
        if (item["style"] is { } style)
        {
            if (style is not JsonObject) return "style must be an object";
            if (style["stroke"] is { } stroke && !BoardItems.IsColor(BoardDocument.AsString(stroke)))
                return "stroke must be a palette color or #rrggbb";
            if (!OneOf(style["strokeWidth"], Widths)) return "strokeWidth must be s, m or l";
            if (!OneOf(style["dash"], Dashes)) return "dash must be solid, dashed or dotted";
            foreach (var arrow in new[] { "startArrow", "endArrow" })
                if (!OneOf(style[arrow], Arrows)) return $"{arrow} must be one of {string.Join(", ", Arrows)}";
        }

        if (item["waypoints"] is { } node)
        {
            if (node is not JsonArray list) return "waypoints must be a list of numbers";
            var numbers = list.Select(p => BoardDocument.IsNumber(p, out var n) ? n : double.NaN).ToList();
            if (CheckWaypoints(numbers) is { } problem) return problem;
        }

        return item["label"] is { } label && BoardText.Check(label) is { } bad ? $"label: {bad}" : null;
    }

    /// <summary>
    /// The first problem of a connector's bends (W2 D2): board coordinates <c>x1, y1, x2, y2, …</c> the line passes
    /// through, in order.
    /// </summary>
    public static string? CheckWaypoints(IReadOnlyList<double> waypoints)
    {
        if (waypoints.Count < 2 || waypoints.Count > MaxWaypoints * 2 || waypoints.Count % 2 != 0)
            return $"waypoints must be an even count of 2 to {MaxWaypoints * 2} numbers";
        return waypoints.Any(p => !double.IsFinite(p)) ? "waypoints must be numbers" : null;
    }

    public static JsonArray WaypointsNode(IReadOnlyList<double> waypoints) =>
        new([.. waypoints.Select(p => (JsonNode)Math.Round(p, 2))]);

    private static string? CheckEnd(JsonNode? node, string? self, IReadOnlyDictionary<string, string> types)
    {
        if (node is not JsonObject end) return "must be { item, anchor } or { x, y }";
        if (end["item"] is { } target)
        {
            var id = BoardDocument.AsString(target);
            if (string.IsNullOrEmpty(id)) return "item must be an item id";
            if (id == self) return "a connector cannot attach to itself";
            if (!types.TryGetValue(id, out var type)) return $"item {id} is not on the board";
            if (type == Type) return $"item {id} is a connector; connectors attach to other items";
            return OneOf(end["anchor"], Anchors) ? null : "anchor must be auto, top, right, bottom or left";
        }

        return BoardDocument.IsNumber(end["x"], out _) && BoardDocument.IsNumber(end["y"], out _)
            ? null
            : "must name an item or have numbers x and y";
    }

    /// <summary>Absent, or a string from the list.</summary>
    private static bool OneOf(JsonNode? node, IReadOnlyList<string> values) =>
        node is null || values.Contains(BoardDocument.AsString(node));
}
