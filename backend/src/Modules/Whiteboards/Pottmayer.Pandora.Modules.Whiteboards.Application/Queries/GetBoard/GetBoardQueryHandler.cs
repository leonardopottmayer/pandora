using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoard;

public sealed class GetBoardQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetBoardQuery, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(GetBoardQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var dto = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            return board is null || content is null ? null : BoardDto.From(board, content);
        }, cancellationToken: ct);

        return dto is null ? Fail([BoardErrors.NotFound]) : Ok(dto);
    }
}
