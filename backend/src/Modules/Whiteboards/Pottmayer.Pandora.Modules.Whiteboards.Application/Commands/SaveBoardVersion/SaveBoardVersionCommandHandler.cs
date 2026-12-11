using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardVersion;

public sealed class SaveBoardVersionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SaveBoardVersionCommand, BoardHistoryEntryDto>
{
    protected override async Task<Result<BoardHistoryEntryDto>> HandleAsync(SaveBoardVersionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (BoardVersion.CleanName(input.Name) is not { } name) return Fail([BoardErrors.InvalidVersionName]);

        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<BoardHistoryEntryDto>.Failure([BoardErrors.NotFound]);
            var now = timeProvider.GetUtcNow();
            var number = await ctx.AcquireRepository<IBoardVersionRepository>().KeepNamedAsync(board.Id, name, now, token);
            return Result<BoardHistoryEntryDto>.Success(
                new BoardHistoryEntryDto(number, now, BoardVersionSource.Named.Value, null, name, board.ItemCount));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
