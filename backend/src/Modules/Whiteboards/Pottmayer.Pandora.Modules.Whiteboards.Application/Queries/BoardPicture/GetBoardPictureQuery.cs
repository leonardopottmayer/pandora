using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.BoardPicture;

/// <param name="FrameId">A frame of the board: its part of the picture, cut out by the frame's box.</param>
public sealed record GetBoardPictureInput(Guid UserId, Guid BoardId, string? FrameId = null);

/// <summary>The board's last picture (spec Q6 D1), or a frame's part of it.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Read)]
public sealed class GetBoardPictureQuery(GetBoardPictureInput input) : QueryBase<GetBoardPictureInput, BoardPictureDto>(input);

public sealed class GetBoardPictureQueryHandler(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage fileStorage,
    IImageProcessor images)
    : QueryHandlerBase<GetBoardPictureQuery, BoardPictureDto>
{
    protected override async Task<Result<BoardPictureDto>> HandleAsync(GetBoardPictureQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (board, content) = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            var content = board is null ? null : await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            return (board, content);
        }, cancellationToken: ct);
        if (board is null || content is null) return Fail(BoardErrors.NotFound);
        if (board.PictureStorageKey is null) return Fail(BoardErrors.NoPicture);
        var blob = await fileStorage.GetAsync(board.PictureStorageKey, ct);
        if (blob is null) return Fail(BoardErrors.NoPicture);

        double x = board.PictureX!.Value, y = board.PictureY!.Value, w = board.PictureW!.Value, h = board.PictureH!.Value;
        var bytes = blob.Content;
        if (input.FrameId is { } frameId)
        {
            var frame = BoardDocument.Items(BoardDocument.Parse(content.Document).Value!).OfType<JsonObject>()
                .FirstOrDefault(i => BoardDocument.AsString(i["id"]) == frameId && BoardContainers.IsFrame(i));
            if (frame is null) return Fail(BoardErrors.ItemNotFound(frameId));
            var size = images.Inspect(bytes)!;
            var scale = size.Width / w;
            double N(string field) => BoardDocument.IsNumber(frame[field], out var n) ? n : 0;
            var cut = images.Crop(bytes, (int)Math.Floor((N("x") - x) * scale), (int)Math.Floor((N("y") - y) * scale),
                (int)Math.Ceiling(N("w") * scale), (int)Math.Ceiling(N("h") * scale));
            if (cut is null) return Fail(BoardErrors.NoPicture);
            (bytes, x, y, w, h) = (cut.Content, N("x"), N("y"), N("w"), N("h"));
        }

        return Ok(new BoardPictureDto(bytes, "image/png", board.PictureVersion!.Value, content.Version, board.PictureTakenAt!.Value, x, y, w, h));
    }
}
