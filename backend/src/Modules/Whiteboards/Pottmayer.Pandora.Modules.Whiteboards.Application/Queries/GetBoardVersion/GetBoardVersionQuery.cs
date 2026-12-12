using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersion;

public sealed record GetBoardVersionInput(Guid UserId, Guid BoardId, long Number);

/// <summary>An earlier state of a board, with its document.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardVersionQuery(GetBoardVersionInput input) : QueryBase<GetBoardVersionInput, BoardHistoryVersionDto>(input);
