namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>Free text on the board; its height follows its text and its fill may be none.</summary>
public sealed class TextType : IBoardItemType
{
    private static readonly string[] Keys = ["text", "style"];
    private static readonly StyleField[] Style = [ItemStyle.FillOrNone, ItemStyle.FontSize, ItemStyle.Font, ItemStyle.Align];

    public string Name => "text";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board) => TextItems.Check(item.Data, Keys, Style);
}
