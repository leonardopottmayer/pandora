using Pottmayer.Pandora.Modules.Notes.Abstractions.Pages;

namespace Pottmayer.Pandora.Modules.Career.Application.Services;

/// <summary>Checks a Notes page link through Notes' own port; Career keeps only the page id (spec D1).</summary>
public sealed class NotesPages(INotePageLookup lookup)
{
    /// <summary>
    /// Whether <paramref name="pageId"/> can be linked: none, the one already linked (a page deleted since stays a
    /// dangling link, shown as "page not found", and saving the rest still works), or a page the user can read.
    /// </summary>
    public async Task<bool> CanLinkAsync(Guid userId, Guid? pageId, Guid? currentPageId, CancellationToken ct)
    {
        if (pageId is null || pageId == currentPageId) return true;
        var titles = await lookup.GetTitlesAsync(userId, [pageId.Value], ct);
        return titles.IsSuccess && titles.Value!.ContainsKey(pageId.Value);
    }
}
