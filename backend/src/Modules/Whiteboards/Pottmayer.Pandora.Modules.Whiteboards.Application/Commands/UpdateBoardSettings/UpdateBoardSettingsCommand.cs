using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UpdateBoardSettings;

/// <param name="Background">A palette color, #rrggbb or none; null leaves it.</param>
/// <param name="View">The board rectangle the board opens on; null leaves it, <paramref name="ClearView"/> removes it.</param>
/// <param name="LineJumps">Whether crossing connectors jump over each other (W2 D4); null leaves it.</param>
public sealed record UpdateBoardSettingsInput(
    Guid UserId, Guid BoardId, string? Background, BoardView? View, bool ClearView, bool? LineJumps = null);

/// <summary>Sets a board's background, initial view (W1 D4) and line jumps (W2 D4).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class UpdateBoardSettingsCommand(UpdateBoardSettingsInput input) : CommandBase<UpdateBoardSettingsInput, BoardVersionDto>(input);
