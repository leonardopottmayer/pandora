namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>A document on the board: a page whose height follows its text (headings, lists, to-dos, quotes, dividers).</summary>
public sealed class DocType : IBoardItemType
{
    private static readonly string[] Keys = ["text", "style"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.FontSize, ItemStyle.Font, ItemStyle.Align];

    public string Name => "doc";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board) => TextItems.Check(item.Data, Keys, Style);
}
