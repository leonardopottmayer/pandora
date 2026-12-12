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

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UploadBoardImage;

public sealed class UploadBoardImageCommandHandler(
    IUnitOfWorkFactory factory,
    [FromKeyedServices(WhiteboardsModule.DatabaseKey)] IFileStorage storage,
    IImageProcessor images,
    TimeProvider timeProvider)
    : CommandHandlerBase<UploadBoardImageCommand, BoardImageDto>
{
    protected override async Task<Result<BoardImageDto>> HandleAsync(UploadBoardImageCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.Content.Length == 0) return Fail([BoardErrors.EmptyImage]);
        if (input.Content.Length > BoardImage.MaxSizeBytes) return Fail([BoardErrors.ImageTooLarge]);
        if (images.Inspect(input.Content) is not { } size) return Fail([BoardErrors.UnsupportedImage]);
        var preview = Math.Max(size.Width, size.Height) > BoardImage.PreviewMaxSide
            ? images.Thumbnail(input.Content, BoardImage.PreviewMaxSide)
            : null;

        var name = string.IsNullOrWhiteSpace(input.FileName) ? "image" : Path.GetFileName(input.FileName.Trim());
        if (name.Length > 255) name = name[^255..];

        var image = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var key = await storage.SaveAsync(name, input.ContentType, input.Content, token);
            var previewKey = preview is null
                ? null
                : await storage.SaveAsync($"{Path.GetFileNameWithoutExtension(name)}.webp", preview.ContentType, preview.Content, token);
            var created = BoardImage.Create(
                input.UserId, input.BoardId, name, input.ContentType, input.Content.Length, size.Width, size.Height,
                storage.Backend, key, previewKey, timeProvider);
            await ctx.AcquireRepository<IBoardImageRepository>().AddAsync(created, token);
            return created;
        }, cancellationToken: ct);

        return Ok(BoardImageDto.From(image));
    }
}
