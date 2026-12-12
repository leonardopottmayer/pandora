using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;

public sealed class GetBoardsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetBoardsQuery, IReadOnlyList<BoardSummaryDto>>
{
    protected override async Task<Result<IReadOnlyList<BoardSummaryDto>>> HandleAsync(GetBoardsQuery request, CancellationToken ct)
    {
        var (boards, pictured) = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = await ctx.AcquireRepository<IBoardRepository>().ListForUserAsync(request.Input.UserId, request.Input.Archived, token);
            var pictured = await ctx.AcquireRepository<IBoardPictureRepository>().WithPictureAsync([.. boards.Select(b => b.Id)], token);
            return (boards, pictured);
        }, cancellationToken: ct);
        return Ok([.. boards.Select(b => BoardSummaryDto.From(b, pictured.Contains(b.Id)))]);
    }
}
