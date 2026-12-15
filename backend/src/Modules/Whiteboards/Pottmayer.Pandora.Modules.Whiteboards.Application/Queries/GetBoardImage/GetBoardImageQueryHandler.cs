using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardImage;

public sealed class GetBoardImageQueryHandler(
    IUnitOfWorkFactory factory, ILibrary library)
    : QueryHandlerBase<GetBoardImageQuery, BoardImageContentDto>
{
    protected override async Task<Result<BoardImageContentDto>> HandleAsync(GetBoardImageQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var image = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IBoardImageRepository>().FindForUserAsync(input.ImageId, input.UserId, token),
            cancellationToken: ct);
        // The preview is the library's thumbnail (the original when the image is already small).
        var file = image is null ? null : await library.OpenAsync(input.UserId, image.LibraryFileId, input.Preview, ct);
        return file is null ? Fail([BoardErrors.ImageNotFound]) : Ok(new BoardImageContentDto(file.FileName, file.ContentType, file.Content));
    }
}
