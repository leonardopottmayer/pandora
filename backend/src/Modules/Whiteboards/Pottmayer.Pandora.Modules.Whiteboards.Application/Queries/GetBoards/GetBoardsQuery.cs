using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;

public sealed record GetBoardsInput(Guid UserId, bool Archived);

/// <summary>The user's boards, active or archived, the last edited first.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardsQuery(GetBoardsInput input) : QueryBase<GetBoardsInput, IReadOnlyList<BoardSummaryDto>>(input);
