using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// One kind of item on a board. The document keeps the fields every item has on the item itself (id, type, z, the box,
/// parent, locked) and the type's own fields in <c>data</c>; the type checks its <c>data</c> and decides where it can sit.
/// Types are registered pieces (<see cref="BoardItemTypes"/>), so a new one is a new class, not another branch in a
/// shared check.
/// </summary>
public interface IBoardItemType
{
    /// <summary>The <c>type</c> value in the document.</summary>
    string Name { get; }

    /// <summary>
    /// Whether the item has a place and size of its own (x, y, w, h, rotation). A connector and a group have none:
    /// their ends or members say where they are.
    /// </summary>
    bool HasBox { get; }

    /// <summary>Whether other items can name it as their <c>parent</c>.</summary>
    bool HoldsItems { get; }

    /// <summary>The first problem with the item's <c>data</c> and its place on the board, or null.</summary>
    string? Check(BoardItem item, BoardCheck board);

    /// <summary>The first problem with <paramref name="parent"/> holding this item, or null.</summary>
    string? CheckParent(BoardItem parent) => null;
}

/// <summary>An item as read from the document: its common fields, its type's <see cref="Data"/> and the raw node.</summary>
public sealed record BoardItem(
    int Index, string Id, IBoardItemType Type, double Z, ItemBox? Box, string? Parent, bool Locked, JsonObject Data,
    JsonObject Node);

/// <summary>An item's place on the board, in board units; rotation in degrees, 0 ≤ r &lt; 360.</summary>
public sealed record ItemBox(double X, double Y, double W, double H, double Rotation);

/// <summary>What a type's check can see of the rest of the board.</summary>
public sealed class BoardCheck(IReadOnlyDictionary<string, BoardItem> byId)
{
    private readonly ILookup<string, BoardItem> _members =
        byId.Values.Where(i => i.Parent is not null).ToLookup(i => i.Parent!, StringComparer.Ordinal);

    public BoardItem? Find(string id) => byId.GetValueOrDefault(id);

    public IEnumerable<BoardItem> MembersOf(string id) => _members[id];
}
