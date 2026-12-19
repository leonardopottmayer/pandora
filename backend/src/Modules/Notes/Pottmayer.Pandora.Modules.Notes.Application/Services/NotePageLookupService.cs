using Pottmayer.Pandora.Modules.Notes.Abstractions.Pages;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPageTitles;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Application.Services;

/// <summary>Routes page lookups through the authorized Notes query.</summary>
public sealed class NotePageLookupService(ISender sender) : INotePageLookup
{
    public async Task<Result<IReadOnlyDictionary<Guid, string>>> GetTitlesAsync(
        Guid userId, IReadOnlyCollection<Guid> pageIds, CancellationToken ct = default)
        => await sender.Send(new GetPageTitlesQuery(new GetPageTitlesInput(userId, pageIds)), ct);
}
