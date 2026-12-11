using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersions;

public sealed record GetBoardVersionsInput(Guid UserId, Guid BoardId, long? Before);

/// <summary>A board's history, newest first, 100 at a time below <c>Before</c>.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardVersionsQuery(GetBoardVersionsInput input)
    : QueryBase<GetBoardVersionsInput, IReadOnlyList<BoardHistoryEntryDto>>(input);
