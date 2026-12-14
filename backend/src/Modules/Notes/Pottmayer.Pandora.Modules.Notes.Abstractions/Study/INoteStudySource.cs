using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Notes.Abstractions.Study;

/// <summary>
/// Reads a Notes folder or page as study material for the Study module, which never reads Notes tables.
/// Goes through the user's Notes permissions: without them the result is a forbidden failure, and a
/// folder or page that is gone is a not-found failure.
/// </summary>
public interface INoteStudySource
{
    Task<Result<NoteStudySource>> ReadAsync(Guid userId, NoteStudySourceRef source, CancellationToken ct = default);

    /// <summary>A page's readable text, block by block, for generating cards from it.</summary>
    Task<Result<NoteStudyPageText>> ReadPageTextAsync(Guid userId, Guid pageId, CancellationToken ct = default);

    /// <summary>
    /// Creates a top-level page from text (markdown line starts become headings, lists, to-dos and quotes)
    /// in a folder, or in the user's default space without one. Returns the page id.
    /// </summary>
    Task<Result<Guid>> CreatePageAsync(Guid userId, string title, string text, Guid? folderId, CancellationToken ct = default);
}

public enum NoteStudySourceKind { Folder, Page }

/// <param name="IncludeChildren">A folder's subfolders, or a page's sub-pages.</param>
public sealed record NoteStudySourceRef(NoteStudySourceKind Kind, Guid Id, bool IncludeChildren);

/// <summary>The source's own name (folder name or page title) and every page it covers, archived ones left out.</summary>
public sealed record NoteStudySource(string Name, IReadOnlyList<NoteStudyPage> Pages);

/// <param name="Version">The page's history number: it grows on every saved change.</param>
public sealed record NoteStudyPage(Guid PageId, string Title, long Version, DateTimeOffset? UpdatedAt);

/// <param name="Blocks">In document order; a heading's text starts with one to three <c>#</c>.</param>
public sealed record NoteStudyPageText(Guid PageId, string Title, long Version, IReadOnlyList<NoteStudyBlock> Blocks);

/// <param name="Id">The block id inside the page, as the editor gives it.</param>
public sealed record NoteStudyBlock(string Id, string Text);
