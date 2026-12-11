using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveCard;

/// <param name="Version">The item's version; checked when the move changes its state.</param>
/// <param name="ColumnId">A leaf of the board that maps a state for the item's type.</param>
/// <param name="LaneId">Null keeps the card's lane.</param>
/// <param name="Reason">One of the transition's reasons; required when the transition has any.</param>
/// <param name="AfterItemId">The card to go right after in the column; with <paramref name="BeforeItemId"/> null too, the rank stays.</param>
/// <param name="BeforeItemId">The card to go right before in the column.</param>
public sealed record MoveCardInput(
    Guid UserId, string Key, Guid BoardId, Guid ItemId, int Version, Guid ColumnId, Guid? LaneId, string? Reason,
    Guid? AfterItemId = null, Guid? BeforeItemId = null);

/// <summary>
/// Puts a card in a leaf and lane. A leaf with another state moves the item through its workflow, like an edit; a
/// leaf sharing the item's state only changes the card's place, recorded as <c>board:{boardId}</c> in its history.
/// </summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class MoveCardCommand(MoveCardInput input) : CommandBase<MoveCardInput, BoardCardDto>(input);
