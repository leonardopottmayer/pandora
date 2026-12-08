using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

public sealed class CreateBoardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateBoardCommand, BoardDto>
{
    protected override async Task<Result<BoardDto>> HandleAsync(CreateBoardCommand request, CancellationToken ct)
    {
        var created = Board.Create(request.Input.UserId, request.Input.Name, timeProvider);
        if (created.IsFailure) return Fail([.. created.Errors]);
        var board = created.Value!;
        var content = BoardContent.Create(board.Id, timeProvider);

        await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            await ctx.AcquireRepository<IBoardRepository>().AddAsync(board, token);
            await ctx.AcquireRepository<IBoardContentRepository>().AddAsync(content, token);
            return true;
        }, cancellationToken: ct);

        return Ok(BoardDto.From(board, content));
    }
}
