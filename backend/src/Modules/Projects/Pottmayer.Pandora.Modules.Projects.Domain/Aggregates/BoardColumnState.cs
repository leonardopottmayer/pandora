namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>The state a leaf column maps for one item type (prj018).</summary>
public sealed class BoardColumnState
{
    public Guid ColumnId { get; private set; }
    public Guid ItemTypeId { get; private set; }
    public Guid StateId { get; private set; }

    private BoardColumnState() { }

    internal static BoardColumnState Create(Guid columnId, Guid itemTypeId, Guid stateId) =>
        new() { ColumnId = columnId, ItemTypeId = itemTypeId, StateId = stateId };

    internal void MapTo(Guid stateId) => StateId = stateId;
}
