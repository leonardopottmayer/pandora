using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddLibraryImage;

public sealed class AddLibraryImageCommandHandler(IUnitOfWorkFactory factory, ILibrary library, TimeProvider timeProvider)
    : CommandHandlerBase<AddLibraryImageCommand, BoardImageDto>
{
    protected override async Task<Result<BoardImageDto>> HandleAsync(AddLibraryImageCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (await library.GetAsync(input.UserId, input.LibraryFileId, ct) is not { } file) return Fail([BoardErrors.ImageNotFound]);
        // The library measures the images it can read; one without a size is not something a board can draw.
        if (file.Width is null) return Fail([BoardErrors.UnsupportedImage]);

        var image = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var created = BoardImage.Create(input.UserId, input.BoardId, file.Id, timeProvider);
            await ctx.AcquireRepository<IBoardImageRepository>().AddAsync(created, token);
            return created;
        }, cancellationToken: ct);

        return Ok(BoardImageDto.From(image, file));
    }
}
