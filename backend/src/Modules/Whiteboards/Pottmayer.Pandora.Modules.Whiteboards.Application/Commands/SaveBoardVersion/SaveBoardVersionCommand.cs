using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardVersion;

public sealed record SaveBoardVersionInput(Guid UserId, Guid BoardId, string Name);

/// <summary>"Save version": keeps the board's current document with a name. Named versions are never pruned.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SaveBoardVersionCommand(SaveBoardVersionInput input) : CommandBase<SaveBoardVersionInput, BoardHistoryEntryDto>(input);
