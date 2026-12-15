using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Application.Queries.LookupMedia;

public sealed class LookupMediaQueryHandler(ILibrary library) : QueryHandlerBase<LookupMediaQuery, IReadOnlyList<MediaItemDto>>
{
    /// <summary>More than a page would ever embed; caps what one request can ask for.</summary>
    private const int MaxIds = 200;

    protected override async Task<Result<IReadOnlyList<MediaItemDto>>> HandleAsync(LookupMediaQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var files = await library.GetManyAsync(input.UserId, [.. input.Ids.Distinct().Take(MaxIds)], ct);
        return Ok([.. files.Select(MediaItemDto.From)]);
    }
}
