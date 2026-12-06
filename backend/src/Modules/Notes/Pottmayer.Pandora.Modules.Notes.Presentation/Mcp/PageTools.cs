using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.CreatePage;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.CreatePageFromTemplate;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.DeletePage;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.MovePage;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.OpenDailyNote;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.PageSettings;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SetPageArchived;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SetPageFavorite;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SetPageTemplate;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.UpdatePage;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetBacklinks;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPage;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPageTree;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.PageViews;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.SearchPages;
using Pottmayer.Pandora.Modules.Notes.Domain.ValueObjects;
using System.Globalization;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

/// <summary>The user's pages, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class PageTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "notes_list_pages", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the pages as a tree (ids, titles, parents), without their blocks. Archived ones only when includeArchived is true.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<IReadOnlyList<PageSummaryDto>> ListAsync(bool includeArchived = false, [Description("Only pages carrying all these tag ids.")] IReadOnlyList<Guid>? tagIds = null, Guid? spaceId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetPageTreeQuery(new GetPageTreeInput(UserId, includeArchived, tagIds, spaceId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_search_pages", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Full-text search over titles and blocks.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<IReadOnlyList<PageSearchResultDto>> SearchAsync(string query, [Description("Only pages carrying all these tag ids.")] IReadOnlyList<Guid>? tagIds = null, Guid? spaceId = null, CancellationToken ct = default) =>
        (await sender.Send(new SearchPagesQuery(new SearchPagesInput(UserId, query, tagIds, spaceId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_list_recent_pages", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The pages the user opened most recently.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<IReadOnlyList<PageSummaryDto>> RecentAsync(int limit = 20, CancellationToken ct = default) =>
        (await sender.Send(new GetRecentPagesQuery(new GetRecentPagesInput(UserId, limit)), ct)).Unwrap();

    [McpServerTool(Name = "notes_get_page", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One page with its blocks.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<PageDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetPageQuery(new GetPageInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "notes_list_backlinks", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The pages that link to or mention a page.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<IReadOnlyList<BacklinkDto>> BacklinksAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetBacklinksQuery(new GetBacklinksInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "notes_create_page", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a page from text or from blocks (send one of them), at the top of a space, in a folder, or under another page.")]
    [RequiresPermission(NotesPermissions.Pages.Create)]
    public async Task<PageDto> CreateAsync(
        string title, [Description("Plain text, one block per line; markdown line starts (#, -, [ ], >) become headings, lists, to-dos and quotes.")] string? text = null, [Description("A block document, as notes_get_page returns it: { \"version\": 1, \"blocks\": [...] }.")] JsonElement? content = null,
        [Description("A page to nest it under.")] Guid? parentId = null, [Description("null uses the default space.")] Guid? spaceId = null,
        Guid? folderId = null, string? icon = null, CancellationToken ct = default) =>
        (await sender.Send(new CreatePageCommand(new CreatePageInput(
            UserId, title, parentId, icon, Blocks(text, content), spaceId, FolderId: folderId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_create_page_from_template", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a page as a copy of a template page.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    [RequiresPermission(NotesPermissions.Pages.Create)]
    public async Task<PageDto> CreateFromTemplateAsync(Guid templateId, string title, Guid? spaceId = null, Guid? folderId = null, CancellationToken ct = default) =>
        (await sender.Send(new CreatePageFromTemplateCommand(new CreatePageFromTemplateInput(UserId, templateId, title, spaceId, folderId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_update_page", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a page's title and icon, and its blocks when content is sent (the whole document, as notes_get_page returns it; omitted keeps them). Use notes_append_to_page to add text.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> UpdateAsync(Guid id, string title, string? icon = null, [Description("A block document, as notes_get_page returns it: { \"version\": 1, \"blocks\": [...] }.")] JsonElement? content = null, CancellationToken ct = default)
    {
        var blocks = content?.GetRawText()
            ?? (await sender.Send(new GetPageQuery(new GetPageInput(UserId, id)), ct)).Unwrap().Content.GetRawText();
        return (await sender.Send(new UpdatePageCommand(new UpdatePageInput(UserId, id, title, icon, blocks)), ct)).Unwrap();
    }

    [McpServerTool(Name = "notes_append_to_page", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds text at the end of a page, keeping what is there.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> AppendAsync(Guid id, [Description("Plain text, one block per line; markdown line starts (#, -, [ ], >) become headings, lists, to-dos and quotes.")] string text, CancellationToken ct = default)
    {
        var page = (await sender.Send(new GetPageQuery(new GetPageInput(UserId, id)), ct)).Unwrap();
        var blocks = PageContent.Parse(page.Content.GetRawText()).Append(PageContent.FromText(text)).Json;
        return (await sender.Send(new UpdatePageCommand(new UpdatePageInput(UserId, id, page.Title, page.Icon, blocks)), ct)).Unwrap();
    }

    [McpServerTool(Name = "notes_move_page", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a page under another page, into a folder or to another space, at a position.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> MoveAsync(
        Guid id, [Description("The new parent page; null for the top level.")] Guid? parentId, int orderIndex = 0,
        Guid? spaceId = null, Guid? folderId = null, CancellationToken ct = default) =>
        (await sender.Send(new MovePageCommand(new MovePageInput(UserId, id, parentId, orderIndex, spaceId, folderId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_favorite_page", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a page to the favorites.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> FavoriteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetPageFavoriteCommand(new SetPageFavoriteInput(UserId, id, Favorite: true)), ct)).Unwrap();

    [McpServerTool(Name = "notes_unfavorite_page", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a page from the favorites.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> UnfavoriteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetPageFavoriteCommand(new SetPageFavoriteInput(UserId, id, Favorite: false)), ct)).Unwrap();

    [McpServerTool(Name = "notes_archive_page", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a page: it leaves the tree but stays searchable.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetPageArchivedCommand(new SetPageArchivedInput(UserId, id, Archived: true)), ct)).Unwrap();

    [McpServerTool(Name = "notes_unarchive_page", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived page back to the tree.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetPageArchivedCommand(new SetPageArchivedInput(UserId, id, Archived: false)), ct)).Unwrap();

    [McpServerTool(Name = "notes_set_page_template", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Marks a page as a template (or not), so new pages can start from it.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> SetTemplateAsync(Guid id, bool isTemplate, CancellationToken ct = default) =>
        (await sender.Send(new SetPageTemplateCommand(new SetPageTemplateInput(UserId, id, isTemplate)), ct)).Unwrap();

    [McpServerTool(Name = "notes_set_page_locked", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Locks a page against edits, or unlocks it.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> SetLockedAsync(Guid id, bool locked, CancellationToken ct = default) =>
        (await sender.Send(new SetPageLockedCommand(new SetPageLockedInput(UserId, id, locked)), ct)).Unwrap();

    [McpServerTool(Name = "notes_set_page_verification", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Marks a page as verified for a number of days (null: no expiry), or clears it.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> SetVerificationAsync(Guid id, bool verified, int? days = null, CancellationToken ct = default) =>
        (await sender.Send(new SetPageVerificationCommand(new SetPageVerificationInput(UserId, id, verified, days)), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_page", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a page, with the pages under it, to the trash.")]
    [RequiresPermission(NotesPermissions.Pages.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeletePageCommand(new DeletePageInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "notes_open_daily_note", OpenWorld = false, UseStructuredContent = true)]
    [Description("Opens the daily note of a date (today when null), creating it from the daily template when it does not exist yet.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    [RequiresPermission(NotesPermissions.Pages.Create)]
    [RequiresPermission(NotesPermissions.Folders.Create)]
    [RequiresPermission(NotesPermissions.Spaces.Read)]
    public async Task<PageDto> OpenDailyAsync(DateOnly? date = null, CancellationToken ct = default) =>
        (await sender.Send(new OpenDailyNoteCommand(new OpenDailyNoteInput(UserId, date, CultureInfo.CurrentUICulture.Name)), ct)).Unwrap();

    /// <summary>The blocks to save: the document sent, or the text read line by line; null for an empty page.</summary>
    private static string? Blocks(string? text, JsonElement? content) =>
        content?.GetRawText() ?? (text is null ? null : PageContent.FromText(text).Json);
}
