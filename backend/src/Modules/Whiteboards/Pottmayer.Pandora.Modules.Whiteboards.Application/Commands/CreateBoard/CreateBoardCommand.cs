using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

public sealed record CreateBoardInput(Guid UserId, string Name);

/// <summary>Creates an empty board.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Create)]
public sealed class CreateBoardCommand(CreateBoardInput input) : CommandBase<CreateBoardInput, BoardDto>(input);
