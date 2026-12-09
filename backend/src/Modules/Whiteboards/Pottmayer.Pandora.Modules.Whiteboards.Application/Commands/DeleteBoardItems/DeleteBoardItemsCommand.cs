using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoardItems;

public sealed record DeleteBoardItemsInput(Guid UserId, Guid BoardId, IReadOnlyList<string> Ids);

/// <summary>Removes items from a board (agents), and the connectors attached to them.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class DeleteBoardItemsCommand(DeleteBoardItemsInput input) : CommandBase<DeleteBoardItemsInput, BoardItemsDeletedDto>(input);
