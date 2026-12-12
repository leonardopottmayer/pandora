namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A titled area that holds items (their <c>parent</c> is the frame) and moves them with it. Never rotated, never
/// inside anything; <c>order</c> places it in the presentation.
/// </summary>
public sealed class FrameType : IBoardItemType
{
    public const int MaxTitleLength = 200;

    private static readonly string[] Keys = ["title", "order", "style"];
    private static readonly StyleField[] Style = [ItemStyle.FillOrNone];

    public string Name => "frame";
    public bool HasBox => true;
    public bool HoldsItems => true;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (Json.UnknownKey(item.Data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (item.Box!.Rotation != 0) return "a frame is not rotated";
        if (item.Data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > MaxTitleLength))
            return $"data.title must be a string of at most {MaxTitleLength} characters";
        if (item.Data["order"] is { } order && !Json.IsNumber(order, out _)) return "data.order must be a number";
        return ItemStyle.Check(item.Data["style"], Style);
    }

    public string? CheckParent(BoardItem parent) => "a frame has no parent";
}
