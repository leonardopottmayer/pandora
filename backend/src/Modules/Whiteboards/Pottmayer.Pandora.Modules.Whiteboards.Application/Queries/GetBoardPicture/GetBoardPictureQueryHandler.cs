using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardPicture;

public sealed class GetBoardPictureQueryHandler(
    IUnitOfWorkFactory factory, [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage storage, IImageProcessor images)
    : QueryHandlerBase<GetBoardPictureQuery, BoardPictureDto>
{
    protected override async Task<Result<BoardPictureDto>> HandleAsync(GetBoardPictureQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var found = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var board = await ctx.AcquireRepository<IBoardRepository>().FindForUserAsync(input.BoardId, input.UserId, token);
            if (board is null) return Result<BoardPictureDto>.Failure([BoardErrors.NotFound]);
            var picture = await ctx.AcquireRepository<IBoardPictureRepository>().GetByIdAsync(board.Id, token);
            var content = await ctx.AcquireRepository<IBoardContentRepository>().FindByBoardAsync(board.Id, token);
            var file = picture is null ? null : await storage.GetAsync(picture.StorageKey, token);
            if (picture is null || content is null || file is null) return Result<BoardPictureDto>.Failure([BoardErrors.NoPicture]);
            if (input.FrameId is { } frameId)
            {
                // The frame's box as the board has it now; the picture may be older, so its edges cut the crop.
                var frame = (JsonNode.Parse(content.Document)?["items"] as JsonArray)?
                    .FirstOrDefault(item => (string?)item?["id"] == frameId && (string?)item?["type"] is "frame" or "slide");
                if (frame is null) return Result<BoardPictureDto>.Failure([BoardErrors.FrameNotFound]);
                var (x, y, w, h) = ((double)frame["x"]!, (double)frame["y"]!, (double)frame["w"]!, (double)frame["h"]!);
                var size = images.Inspect(file.Content);
                var pixels = size is null ? null : picture.PixelsOf(x, y, w, h, size.Width, size.Height);
                var cut = pixels is { } p ? images.Crop(file.Content, p.X, p.Y, p.Width, p.Height) : null;
                if (cut is null) return Result<BoardPictureDto>.Failure([BoardErrors.FrameNotInPicture]);
                return Result<BoardPictureDto>.Success(new BoardPictureDto(
                    cut.Content, picture.DocumentVersion, content.Version, picture.TakenAt, x, y, w, h));
            }
            return Result<BoardPictureDto>.Success(new BoardPictureDto(
                file.Content, picture.DocumentVersion, content.Version, picture.TakenAt, picture.X, picture.Y, picture.W, picture.H));
        }, cancellationToken: ct);

        return found.IsFailure ? Fail([.. found.Errors]) : Ok(found.Value!);
    }
}
