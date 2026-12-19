using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Abstractions.Pages;

/// <summary>
/// Lets another module keep links to Notes pages without reading Notes tables (Career links a company,
/// position or project to a page). Goes through the user's Notes permissions: without them the result is a
/// forbidden failure.
/// </summary>
public interface INotePageLookup
{
    /// <summary>The titles of the user's pages among <paramref name="pageIds"/>; a page that is gone is left out.</summary>
    Task<Result<IReadOnlyDictionary<Guid, string>>> GetTitlesAsync(
        Guid userId, IReadOnlyCollection<Guid> pageIds, CancellationToken ct = default);
}
