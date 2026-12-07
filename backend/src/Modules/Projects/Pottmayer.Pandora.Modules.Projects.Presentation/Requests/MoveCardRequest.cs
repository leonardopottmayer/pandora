namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Version">The item's version, checked when the move changes its state.</param>
/// <param name="LaneId">Null keeps the card's lane.</param>
/// <param name="Reason">One of the transition's reasons; required when the transition has any.</param>
/// <param name="AfterItemId">The card to go right after; with <paramref name="BeforeItemId"/>, sets the card's rank.</param>
/// <param name="BeforeItemId">The card to go right before.</param>
public sealed record MoveCardRequest(
    Guid ItemId, int Version, Guid ColumnId, Guid? LaneId, string? Reason, Guid? AfterItemId = null, Guid? BeforeItemId = null);
