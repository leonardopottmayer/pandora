using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Library;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Files.Application.Commands.UploadLibraryFile;

public sealed class UploadLibraryFileCommandHandler(LibraryStore store)
    : CommandHandlerBase<UploadLibraryFileCommand, LibraryFileDto>
{
    protected override async Task<Result<LibraryFileDto>> HandleAsync(UploadLibraryFileCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await store.AddAsync(input.UserId, input.FolderId, null, input.FileName, input.ContentType, input.Content, ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(LibraryFileDto.From(result.Value!, [], 0));
    }
}
