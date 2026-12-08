using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UpdateBoardItems;

public sealed record UpdateBoardItemsInput(Guid UserId, Guid BoardId, IReadOnlyList<BoardItemChange> Changes);

/// <summary>Moves, resizes, restyles or rewrites items of a board (agents).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class UpdateBoardItemsCommand(UpdateBoardItemsInput input) : CommandBase<UpdateBoardItemsInput, BoardVersionDto>(input);
