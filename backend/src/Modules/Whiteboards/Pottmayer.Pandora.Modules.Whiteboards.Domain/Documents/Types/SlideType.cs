namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A presentation slide: a 16:9 area that holds items like a frame, with speaker <c>notes</c>; <c>order</c> places
/// it in the presentation. A board with slides presents them instead of its frames.
/// </summary>
public sealed class SlideType : IBoardItemType
{
    public const int MaxNotesLength = 5000;

    private static readonly string[] Keys = ["title", "notes", "order", "style"];
    private static readonly StyleField[] Style = [ItemStyle.Fill];

    public string Name => "slide";
    public bool HasBox => true;
    public bool HoldsItems => true;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (Json.UnknownKey(item.Data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (item.Box!.Rotation != 0) return "a slide is not rotated";
        if (item.Data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > FrameType.MaxTitleLength))
            return $"data.title must be a string of at most {FrameType.MaxTitleLength} characters";
        if (item.Data["notes"] is { } notes && (Json.AsString(notes) is not { } n || n.Length > MaxNotesLength))
            return $"data.notes must be a string of at most {MaxNotesLength} characters";
        if (item.Data["order"] is { } order && !Json.IsNumber(order, out _)) return "data.order must be a number";
        return ItemStyle.Check(item.Data["style"], Style);
    }

    public string? CheckParent(BoardItem parent) => "a slide has no parent";
}
