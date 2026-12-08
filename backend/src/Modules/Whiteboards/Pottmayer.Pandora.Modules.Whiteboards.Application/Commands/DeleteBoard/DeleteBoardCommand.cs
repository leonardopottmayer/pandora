using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;

public sealed record DeleteBoardInput(Guid UserId, Guid BoardId);

/// <summary>Deletes a board and its document for good (archive keeps it).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Delete)]
public sealed class DeleteBoardCommand(DeleteBoardInput input) : CommandBase<DeleteBoardInput, bool>(input);
