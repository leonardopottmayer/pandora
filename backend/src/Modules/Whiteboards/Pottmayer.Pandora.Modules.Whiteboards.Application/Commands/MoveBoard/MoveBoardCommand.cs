using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveBoard;

public sealed record MoveBoardInput(Guid UserId, Guid BoardId, Guid? FolderId);
/// <summary>Moves a board into a folder, or to the root (<c>FolderId</c> null).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class MoveBoardCommand(MoveBoardInput input) : CommandBase<MoveBoardInput, BoardSummaryDto>(input);
