using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.BoardVersions;

public sealed record ListBoardVersionsInput(Guid UserId, Guid BoardId, long? Before);

/// <summary>A board's history, newest first, 100 at a time below <c>Before</c>.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class ListBoardVersionsQuery(ListBoardVersionsInput input)
    : QueryBase<ListBoardVersionsInput, IReadOnlyList<BoardHistoryEntryDto>>(input);

public sealed class ListBoardVersionsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<ListBoardVersionsQuery, IReadOnlyList<BoardHistoryEntryDto>>
{
    public const int PageSize = 100;

    protected override async Task<Result<IReadOnlyList<BoardHistoryEntryDto>>> HandleAsync(ListBoardVersionsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            return board is null ? null : await ctx.AcquireRepository<IBoardVersionRepository>().ListAsync(board.Id, input.Before, PageSize, token);
        }, cancellationToken: ct);

        return found is null ? Fail([BoardErrors.NotFound]) : Ok([.. found.Select(BoardHistoryEntryDto.From)]);
    }
}

public sealed record GetBoardVersionInput(Guid UserId, Guid BoardId, long Number);

/// <summary>An earlier state of a board, with its document.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardVersionQuery(GetBoardVersionInput input) : QueryBase<GetBoardVersionInput, BoardHistoryVersionDto>(input);

public sealed class GetBoardVersionQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetBoardVersionQuery, BoardHistoryVersionDto>
{
    protected override async Task<Result<BoardHistoryVersionDto>> HandleAsync(GetBoardVersionQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<BoardHistoryVersionDto>.Failure([BoardErrors.NotFound]);
            var version = await ctx.AcquireRepository<IBoardVersionRepository>().FindAsync(board.Id, input.Number, token);
            return version is null
                ? Result<BoardHistoryVersionDto>.Failure([BoardErrors.VersionNotFound])
                : Result<BoardHistoryVersionDto>.Success(BoardHistoryVersionDto.From(version));
        }, cancellationToken: ct);

        return found.IsFailure ? Fail([.. found.Errors]) : Ok(found.Value!);
    }
}
