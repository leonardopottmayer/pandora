namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Version">The item's version, checked when the move changes its state.</param>
/// <param name="LaneId">Null keeps the card's lane.</param>
/// <param name="Reason">One of the transition's reasons; required when the transition has any.</param>
public sealed record MoveCardRequest(Guid ItemId, int Version, Guid ColumnId, Guid? LaneId, string? Reason);
