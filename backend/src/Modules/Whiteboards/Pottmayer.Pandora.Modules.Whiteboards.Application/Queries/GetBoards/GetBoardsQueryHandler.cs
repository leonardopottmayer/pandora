using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;

public sealed class GetBoardsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetBoardsQuery, IReadOnlyList<BoardSummaryDto>>
{
    protected override async Task<Result<IReadOnlyList<BoardSummaryDto>>> HandleAsync(GetBoardsQuery request, CancellationToken ct)
    {
        var boards = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IBoardRepository>().ListForUserAsync(request.Input.UserId, request.Input.Archived, token),
            cancellationToken: ct);
        return Ok([.. boards.Select(BoardSummaryDto.From)]);
    }
}
