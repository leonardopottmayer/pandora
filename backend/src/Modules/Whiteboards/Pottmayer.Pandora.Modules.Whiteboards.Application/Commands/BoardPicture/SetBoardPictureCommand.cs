using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.BoardPicture;

/// <param name="Version">The document version the picture shows.</param>
/// <param name="X">The board area it covers, in board units (likewise Y, W, H).</param>
public sealed record SetBoardPictureInput(Guid UserId, Guid BoardId, byte[] Content, int Version, double X, double Y, double W, double H);

/// <summary>
/// Keeps the picture the web took of a board (spec Q6 D1): what an agent sees, and the board list's thumbnail. The
/// previous picture's bytes stay in storage (<c>ponytail:</c> a sweep when storage matters, as Q5's images).
/// </summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SetBoardPictureCommand(SetBoardPictureInput input) : CommandBase<SetBoardPictureInput, bool>(input);

public sealed class SetBoardPictureCommandHandler(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage fileStorage,
    IImageProcessor images,
    TimeProvider timeProvider)
    : CommandHandlerBase<SetBoardPictureCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(SetBoardPictureCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var size = input.Content.Length is > 0 and <= (int)Board.PictureMaxBytes ? images.Inspect(input.Content) : null;
        if (size is null || Math.Max(size.Width, size.Height) > Board.PictureMaxSide || !IsPng(input.Content)
            || !(input.W > 0 && input.H > 0))
            return Fail(BoardErrors.InvalidPicture);

        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token), cancellationToken: ct);
        if (found is null) return Fail(BoardErrors.NotFound);

        var key = await fileStorage.SaveAsync("picture.png", "image/png", input.Content, ct);
        var saved = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var boards = ctx.AcquireRepository<IBoardRepository>();
            var board = await boards.FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return false;
            board.SetPicture(fileStorage.Backend, key, input.Version, input.X, input.Y, input.W, input.H, timeProvider);
            await boards.UpdateAsync(board, token);
            return true;
        }, cancellationToken: ct);
        return saved ? Ok(true) : Fail(BoardErrors.NotFound);
    }

    private static bool IsPng(byte[] content) =>
        content.Length > 8 && content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47;
}
