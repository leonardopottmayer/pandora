using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersions;

public sealed class GetBoardVersionsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetBoardVersionsQuery, IReadOnlyList<BoardHistoryEntryDto>>
{
    public const int PageSize = 100;

    protected override async Task<Result<IReadOnlyList<BoardHistoryEntryDto>>> HandleAsync(GetBoardVersionsQuery request, CancellationToken ct)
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
