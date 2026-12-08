using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardItems;

public sealed record GetBoardItemsInput(Guid UserId, Guid BoardId);

/// <summary>A board's items for agents: common fields and the text, exact and plain.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardItemsQuery(GetBoardItemsInput input) : QueryBase<GetBoardItemsInput, BoardItemsTextDto>(input);
