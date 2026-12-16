using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Modules.Notes.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Application.Commands.UploadMedia;

public sealed class UploadMediaCommandHandler(ILibrary library) : CommandHandlerBase<UploadMediaCommand, MediaItemDto>
{
    protected override async Task<Result<MediaItemDto>> HandleAsync(UploadMediaCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var added = await library.AddAsync(input.UserId, LibraryModules.Notes, input.FileName, input.ContentType, input.Content, ct);
        return added.File is { } file
            ? Ok(MediaItemDto.From(file))
            : Fail(added.ErrorCode == "Files.LibraryFileEmpty" ? MediaErrors.Empty : MediaErrors.TooLarge);
    }
}
