using Pottmayer.Pandora.Modules.Files.Abstractions.Library;
using Pottmayer.Pandora.Modules.Notes.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Notes.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Notes.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Notes.Application.Services;

/// <summary>
/// Keeps <see cref="PageMedia"/> in step with a page's blocks, the way <see cref="PageLinkSynchronizer"/>
/// keeps the wiki graph: a save works out the whole set again and reconciles it, so saving the same
/// text twice changes nothing and a removed image drops its row.
/// </summary>
internal static class PageMediaSynchronizer
{
    /// <summary>
    /// Rewrites the rows of <paramref name="page"/>, from its blocks, its cover and its icon. An id that is not one of the
    /// owner's library files, or no longer exists, produces no row.
    /// </summary>
    public static async Task RebuildAsync(
        Page page, PageContent content, ILibrary library, IPageMediaRepository pageMedia, TimeProvider timeProvider, CancellationToken ct)
    {
        // The blocks' items, the cover's and the icon's: a cover or an icon from the library is a use of it too.
        IReadOnlyCollection<Guid> referenced = [.. content.MediaIds
            .Concat(PageAppearance.Parse(page.Appearance).CoverMediaId is { } cover ? [cover] : [])
            .Concat(IconMediaId(page.Icon) is { } icon ? [icon] : [])
            .Distinct()];
        var owned = referenced.Count == 0
            ? []
            : (await library.GetManyAsync(page.UserId, referenced, ct)).Select(f => f.Id).ToHashSet();

        var existing = await pageMedia.GetByPageAsync(page.Id, ct);
        var stale = existing.Where(r => !owned.Contains(r.MediaId)).ToList();
        if (stale.Count > 0)
            await pageMedia.RemoveRangeAsync(stale, ct);

        // Only new rows are inserted, never delete-then-insert, which the unique index would reject.
        var kept = existing.Select(r => r.MediaId).ToHashSet();
        foreach (var mediaId in owned.Where(id => !kept.Contains(id)))
            await pageMedia.AddAsync(PageMedia.Create(page.Id, mediaId, timeProvider), ct);
    }

    /// <summary>The library item of an icon written as <c>media:{id}</c> (the front's <c>lib/pageIcon.ts</c>).</summary>
    private static Guid? IconMediaId(string? icon) =>
        icon is not null && icon.StartsWith("media:", StringComparison.Ordinal) && Guid.TryParse(icon.AsSpan(6), out var id) ? id : null;
}
