namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>A sticky note: text on a colored square; <c>fontSize: auto</c> shrinks the text to fit it.</summary>
public sealed class StickyType : IBoardItemType
{
    private static readonly string[] Keys = ["text", "style"];
    private static readonly StyleField[] Style =
        [ItemStyle.Fill, ItemStyle.FontSizeOrAuto, ItemStyle.Font, ItemStyle.Align, ItemStyle.VerticalAlign];

    public string Name => "sticky";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board) => TextItems.Check(item.Data, Keys, Style);
}
