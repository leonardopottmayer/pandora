using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UploadImage;

public sealed record UploadBoardImageInput(Guid UserId, Guid? BoardId, string FileName, string ContentType, byte[] Content);

/// <summary>
/// Stores an image for the user's boards (spec Q5): measured upright, with a WebP preview when its longer side is over
/// <see cref="BoardImage.PreviewMaxSide"/>. Bytes the image processor cannot read are refused.
/// </summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class UploadBoardImageCommand(UploadBoardImageInput input) : CommandBase<UploadBoardImageInput, BoardImageDto>(input);

public sealed class UploadBoardImageCommandHandler(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage fileStorage,
    IImageProcessor images,
    TimeProvider timeProvider)
    : CommandHandlerBase<UploadBoardImageCommand, BoardImageDto>
{
    protected override async Task<Result<BoardImageDto>> HandleAsync(UploadBoardImageCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.Content.Length == 0)
            return Fail(BoardErrors.EmptyImage);
        if (input.Content.Length > BoardImage.MaxSizeBytes)
            return Fail(BoardErrors.ImageTooLarge);

        var size = images.Inspect(input.Content);
        if (size is null)
            return Fail(BoardErrors.UnsupportedImage);
        var preview = Math.Max(size.Width, size.Height) > BoardImage.PreviewMaxSide
            ? images.Thumbnail(input.Content, BoardImage.PreviewMaxSide)
            : null;

        // The bytes go first (as object storage would), then the row that points at them.
        var name = string.IsNullOrWhiteSpace(input.FileName) ? "image" : Path.GetFileName(input.FileName.Trim());
        if (name.Length > 255) name = name[^255..];
        var key = await fileStorage.SaveAsync(name, input.ContentType, input.Content, ct);
        var previewKey = preview is null
            ? null
            : await fileStorage.SaveAsync($"{Path.GetFileNameWithoutExtension(name)}.webp", preview.ContentType, preview.Content, ct);

        var image = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var created = BoardImage.Create(
                input.UserId, input.BoardId, name, input.ContentType, input.Content.Length, size.Width, size.Height,
                fileStorage.Backend, key, previewKey, timeProvider);
            await ctx.AcquireRepository<IBoardImageRepository>().AddAsync(created, token);
            return created;
        }, cancellationToken: ct);

        return Ok(BoardImageDto.From(image));
    }
}
