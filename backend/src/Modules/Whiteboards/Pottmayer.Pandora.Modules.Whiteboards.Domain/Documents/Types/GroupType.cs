namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>Items picked and moved as one. It has no box (its members make it) and no data, and needs a member.</summary>
public sealed class GroupType : IBoardItemType
{
    public string Name => "group";
    public bool HasBox => false;
    public bool HoldsItems => true;

    public string? Check(BoardItem item, BoardCheck board)
    {
        if (item.Data.Count > 0) return "a group's data is empty";
        return board.MembersOf(item.Id).Any() ? null : "a group needs at least one member";
    }
}
