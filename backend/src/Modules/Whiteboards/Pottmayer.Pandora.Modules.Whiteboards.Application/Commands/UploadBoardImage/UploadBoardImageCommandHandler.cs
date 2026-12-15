using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UploadBoardImage;

public sealed class UploadBoardImageCommandHandler(
    IUnitOfWorkFactory factory,
    ILibrary library,
    IImageProcessor images,
    TimeProvider timeProvider)
    : CommandHandlerBase<UploadBoardImageCommand, BoardImageDto>
{
    protected override async Task<Result<BoardImageDto>> HandleAsync(UploadBoardImageCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (input.Content.Length == 0) return Fail([BoardErrors.EmptyImage]);
        if (input.Content.Length > BoardImage.MaxSizeBytes) return Fail([BoardErrors.ImageTooLarge]);
        if (images.Inspect(input.Content) is null) return Fail([BoardErrors.UnsupportedImage]);

        var name = string.IsNullOrWhiteSpace(input.FileName) ? "image" : Path.GetFileName(input.FileName.Trim());
        if (name.Length > 255) name = name[^255..];

        // The file goes to the library's Whiteboards folder (which measures it and makes its thumbnail) first,
        // then the image row the board items point at.
        var added = await library.AddAsync(input.UserId, LibraryModules.Whiteboards, name, input.ContentType, input.Content, ct);
        if (added.File is not { } file) return Fail([BoardErrors.ImageTooLarge]);

        var image = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var created = BoardImage.Create(input.UserId, input.BoardId, file.Id, timeProvider);
            await ctx.AcquireRepository<IBoardImageRepository>().AddAsync(created, token);
            return created;
        }, cancellationToken: ct);

        return Ok(BoardImageDto.From(image, file));
    }
}
