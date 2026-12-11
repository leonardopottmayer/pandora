namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// Where a card was put on a board (prj020). Read with the item's state: a column that no longer maps it is ignored
/// (<see cref="Board.PlaceCard"/>).
/// </summary>
public sealed class BoardItem
{
    public Guid BoardId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid ColumnId { get; private set; }
    public Guid LaneId { get; private set; }

    private BoardItem() { }

    public static BoardItem Create(Guid boardId, Guid itemId, Guid columnId, Guid laneId) =>
        new() { BoardId = boardId, ItemId = itemId, ColumnId = columnId, LaneId = laneId };

    public void MoveTo(Guid columnId, Guid laneId) => (ColumnId, LaneId) = (columnId, laneId);
}
