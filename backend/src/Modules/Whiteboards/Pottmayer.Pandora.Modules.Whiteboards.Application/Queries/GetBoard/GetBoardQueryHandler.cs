using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoard;

public sealed class GetBoardQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetBoardQuery, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(GetBoardQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            return (board, content);
        }, cancellationToken: ct);

        return found.board is null || found.content is null ? Fail([BoardErrors.NotFound]) : Ok(BoardDto.From(found.board, found.content));
    }
}
