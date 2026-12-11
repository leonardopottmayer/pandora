using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoard;

public sealed record GetBoardInput(Guid UserId, Guid BoardId);

/// <summary>A board with its document.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardQuery(GetBoardInput input) : QueryBase<GetBoardInput, BoardDto>(input);
