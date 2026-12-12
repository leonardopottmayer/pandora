using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;

public sealed record RenameBoardInput(Guid UserId, Guid BoardId, string Name);

[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class RenameBoardCommand(RenameBoardInput input) : CommandBase<RenameBoardInput, BoardSummaryDto>(input);
