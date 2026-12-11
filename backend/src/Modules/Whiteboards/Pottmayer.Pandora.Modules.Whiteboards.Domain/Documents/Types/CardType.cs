namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A flip card: a front (<c>text</c>) and a back (<c>back</c>), each on its own fill; <c>flipped</c> shows the back.
/// </summary>
public sealed class CardType : IBoardItemType
{
    private static readonly string[] Keys = ["text", "back", "flipped", "style"];
    private static readonly StyleField[] Style =
    [
        ItemStyle.Fill, ItemStyle.BackFill, ItemStyle.FillOpacity, ItemStyle.FontSizeOrAuto, ItemStyle.Font,
        ItemStyle.Align, ItemStyle.VerticalAlign,
    ];

    public string Name => "card";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (item.Data["back"] is { } back && RichText.Check(back) is { } problem) return $"back: {problem}";
        if (item.Data["flipped"] is { } flipped && !Json.IsBool(flipped)) return "data.flipped must be true or false";
        return TextItems.Check(item.Data, Keys, Style);
    }
}
