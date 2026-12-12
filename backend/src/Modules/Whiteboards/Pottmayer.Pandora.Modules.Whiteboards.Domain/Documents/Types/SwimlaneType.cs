using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A titled pool split into <c>lanes</c> (rows, or columns when <c>direction</c> is vertical), each with a title and a
/// size relative to the others. Like a frame it holds items and is never rotated; it can sit in a frame.
/// </summary>
public sealed class SwimlaneType : IBoardItemType
{
    public const int MaxLanes = 20;
    public const int MaxTitleLength = 200;

    private static readonly string[] Keys = ["title", "direction", "lanes", "style"];
    private static readonly string[] LaneKeys = ["title", "size"];
    private static readonly string[] Directions = ["horizontal", "vertical"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.FillOpacity];

    public string Name => "swimlane";
    public bool HasBox => true;
    public bool HoldsItems => true;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (item.Box!.Rotation != 0) return "a swimlane is not rotated";
        if (data["title"] is { } title && !IsTitle(title)) return $"data.title must be a string of at most {MaxTitleLength} characters";
        if (!Json.AbsentOrOneOf(data["direction"], Directions)) return "data.direction must be horizontal or vertical";
        if (data["lanes"] is not JsonArray lanes || lanes.Count is 0 or > MaxLanes) return $"data.lanes must be 1 to {MaxLanes} lanes";
        for (var i = 0; i < lanes.Count; i++)
        {
            if (lanes[i] is not JsonObject lane || Json.UnknownKey(lane, LaneKeys) is not null
                || (lane["title"] is { } laneTitle && !IsTitle(laneTitle)) || !Json.IsNumber(lane["size"], out var size) || size <= 0)
                return $"data.lanes[{i}] must be {{ title, size }}: a title of at most {MaxTitleLength} characters and a size above 0";
        }
        return ItemStyle.Check(data["style"], Style);
    }

    public string? CheckParent(BoardItem parent) => parent.Type.Name is "frame" or "slide" ? null : "a swimlane can only sit in a frame or a slide";

    private static bool IsTitle(JsonNode node) => Json.AsString(node) is { } text && text.Length <= MaxTitleLength;
}
