using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Modules.Notes.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.GetMediaContent;

public sealed class GetMediaContentQueryHandler(ILibrary library) : QueryHandlerBase<GetMediaContentQuery, MediaContentDto>
{
    protected override async Task<Result<MediaContentDto>> HandleAsync(GetMediaContentQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var content = await library.OpenAsync(input.UserId, input.MediaId, input.Thumbnail, ct);
        return content is null ? Fail(MediaErrors.NotFound) : Ok(MediaContentDto.From(content));
    }
}
