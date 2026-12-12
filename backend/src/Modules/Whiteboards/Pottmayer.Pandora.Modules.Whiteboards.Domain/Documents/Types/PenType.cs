using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A freehand stroke: <c>points</c> as x, y pairs from 0 to 1 across its box, drawn as a smooth line in its
/// <c>stroke</c> color and width; <c>highlight</c> draws it as a highlighter (wide, see-through).
/// </summary>
public sealed class PenType : IBoardItemType
{
    /// <summary>The most points a stroke keeps.</summary>
    public const int MaxPoints = 5000;

    private static readonly string[] Keys = ["points", "highlight", "style"];
    private static readonly StyleField[] Style = [ItemStyle.Stroke, ItemStyle.StrokeWidth];

    public string Name => "pen";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (Json.UnknownKey(item.Data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (item.Data["points"] is not JsonArray points || points.Count < 4 || points.Count % 2 != 0 || points.Count > MaxPoints * 2)
            return $"data.points must be 2 to {MaxPoints} x, y pairs";
        if (points.Any(p => !Json.IsNumber(p, out var v) || v < 0 || v > 1)) return "data.points must be numbers from 0 to 1";
        if (item.Data["highlight"] is { } highlight && !Json.IsBool(highlight)) return "data.highlight must be true or false";
        return ItemStyle.Check(item.Data["style"], Style);
    }
}
