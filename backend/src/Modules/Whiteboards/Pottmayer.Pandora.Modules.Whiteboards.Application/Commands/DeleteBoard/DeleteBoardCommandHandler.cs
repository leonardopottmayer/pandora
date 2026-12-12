using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;

public sealed class DeleteBoardCommandHandler(
    IUnitOfWorkFactory factory, [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage storage)
    : CommandHandlerBase<DeleteBoardCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<bool>.Failure([BoardErrors.NotFound]);

            // The content, versions and picture row go through ON DELETE CASCADE; the picture's file does not.
            if (await ctx.AcquireRepository<IBoardPictureRepository>().GetByIdAsync(board.Id, token) is { } picture)
                await storage.DeleteAsync(picture.StorageKey, token);
            await boards.RemoveAsync(board, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
