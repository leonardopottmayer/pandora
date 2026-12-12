using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardPicture;

public sealed class SetBoardPictureCommandHandler(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage storage,
    TimeProvider timeProvider)
    : CommandHandlerBase<SetBoardPictureCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(SetBoardPictureCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!BoardPicture.IsValidFile(input.Content)) return Fail([BoardErrors.InvalidPicture]);

        var result = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<string>.Failure([BoardErrors.NotFound]);

            var key = await storage.SaveAsync("picture.png", "image/png", input.Content, token);
            var pictures = ctx.AcquireRepository<IBoardPictureRepository>();
            var picture = await pictures.GetByIdAsync(board.Id, token);
            if (picture is null)
            {
                var created = BoardPicture.Create(
                    board.Id, storage.Backend, key, input.Version, input.X, input.Y, input.W, input.H, timeProvider);
                if (created.IsFailure) return Result<string>.Failure(created.Errors);
                await pictures.AddAsync(created.Value!, token);
                return Result<string>.Success(string.Empty);
            }

            // The replaced file is deleted after the commit; an empty key means there was none.
            var previous = picture.StorageKey;
            if (picture.Replace(storage.Backend, key, input.Version, input.X, input.Y, input.W, input.H, timeProvider) is { } error)
                return Result<string>.Failure([error]);
            await pictures.UpdateAsync(picture, token);
            return Result<string>.Success(previous);
        }, cancellationToken: ct);
        if (result.IsFailure) return Fail([.. result.Errors]);

        // The replaced picture's file goes once the new one is stored; a failure here only leaves an orphan file.
        if (result.Value is { Length: > 0 } replaced) await storage.DeleteAsync(replaced, ct);
        return Ok(true);
    }
}
