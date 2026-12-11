using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardArchived;

public sealed record SetBoardArchivedInput(Guid UserId, Guid BoardId, bool Archived);

/// <summary>Archives a board (it leaves the main list) or brings it back.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SetBoardArchivedCommand(SetBoardArchivedInput input) : CommandBase<SetBoardArchivedInput, BoardSummaryDto>(input);
