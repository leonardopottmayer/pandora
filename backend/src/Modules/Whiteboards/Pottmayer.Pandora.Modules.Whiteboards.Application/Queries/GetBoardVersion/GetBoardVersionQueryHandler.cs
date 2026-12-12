using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Queries;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersion;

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
