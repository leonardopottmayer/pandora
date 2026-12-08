using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddBoardItems;

public sealed record AddBoardItemsInput(Guid UserId, Guid BoardId, IReadOnlyList<NewBoardItem> Items);

/// <summary>Adds sticky notes and shapes to a board (agents).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class AddBoardItemsCommand(AddBoardItemsInput input) : CommandBase<AddBoardItemsInput, BoardItemsAddedDto>(input);
