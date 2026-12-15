using Pottmayer.Pandora.Modules.Notes.Domain.Aggregates;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;

public interface IPageMediaRepository : IStandardRepository<PageMedia, Guid>
{
    /// <summary>The rows of one page — the set a save rewrites.</summary>
    Task<IReadOnlyList<PageMedia>> GetByPageAsync(Guid pageId, CancellationToken ct = default);

    /// <summary>The rows showing any of <paramref name="mediaIds"/> — where the library finds a file's uses.</summary>
    Task<IReadOnlyList<PageMedia>> GetByMediaAsync(IReadOnlyCollection<Guid> mediaIds, CancellationToken ct = default);

    /// <summary>Drops every row of a page. Runs when the page is deleted.</summary>
    Task RemoveByPageAsync(Guid pageId, CancellationToken ct = default);
}
