using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Pandora.Modules.Files.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFileContent;

public sealed class GetLibraryFileContentQueryHandler(LibraryStore store)
    : QueryHandlerBase<GetLibraryFileContentQuery, LibraryContentDto>
{
    protected override async Task<Result<LibraryContentDto>> HandleAsync(GetLibraryFileContentQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var opened = await store.OpenAsync(input.UserId, input.FileId, input.Thumbnail, ct);
        return opened is not { } o
            ? Fail(LibraryErrors.FileNotFound)
            : Ok(new LibraryContentDto(o.File.DownloadName, o.Blob.ContentType, o.Blob.Content));
    }
}
