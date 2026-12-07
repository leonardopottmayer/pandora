namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A node of a board's column tree (prj017). A group has children and only a header; a leaf holds cards and maps one
/// state per item type of the board's level (prj018).
/// </summary>
public sealed class BoardColumn
{
    public Guid Id { get; private set; }
    public Guid BoardId { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Color { get; private set; }
    public int? WipLimit { get; private set; }
    public string? DefinitionOfDone { get; private set; }
    public int Position { get; private set; }

    private readonly List<BoardColumnState> _states = [];

    /// <summary>The state this column maps for each type; empty on a group.</summary>
    public IReadOnlyList<BoardColumnState> States => _states;

    private BoardColumn() { }

    internal static BoardColumn Create(Guid boardId, Guid? parentId, string name, string? color, int? wipLimit, string? definitionOfDone, int position) =>
        new()
        {
            Id = Guid.CreateVersion7(), BoardId = boardId, ParentId = parentId, Name = name, Color = color, WipLimit = wipLimit,
            DefinitionOfDone = definitionOfDone, Position = position,
        };

    /// <summary>The state mapped for <paramref name="itemTypeId"/>, or null.</summary>
    public Guid? StateFor(Guid itemTypeId) => _states.FirstOrDefault(s => s.ItemTypeId == itemTypeId)?.StateId;

    internal void Edit(string name, string? color, int? wipLimit, string? definitionOfDone) =>
        (Name, Color, WipLimit, DefinitionOfDone) = (name, color, wipLimit, definitionOfDone);

    internal void MoveTo(Guid? parentId, int position) => (ParentId, Position) = (parentId, position);

    /// <summary>Replaces the mappings. A type kept from the old set keeps its row (its key is the column and the type).</summary>
    internal void SetStates(IReadOnlyList<(Guid ItemTypeId, Guid StateId)> mappings)
    {
        _states.RemoveAll(old => mappings.All(m => m.ItemTypeId != old.ItemTypeId));
        foreach (var (typeId, stateId) in mappings)
        {
            if (_states.FirstOrDefault(s => s.ItemTypeId == typeId) is { } kept) kept.MapTo(stateId);
            else _states.Add(BoardColumnState.Create(Id, typeId, stateId));
        }
    }
}
