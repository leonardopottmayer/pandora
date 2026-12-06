using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.Comments;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.RestorePageVersion;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.Trash;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPageVersion;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetPageVersions;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

/// <summary>The saved versions, comments and trash of the user's pages, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class PageHistoryTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "notes_list_page_versions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A page's saved versions, newest first; before pages back through older ones.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<IReadOnlyList<PageVersionSummaryDto>> ListVersionsAsync(Guid id, long? before = null, CancellationToken ct = default) =>
        (await sender.Send(new GetPageVersionsQuery(new GetPageVersionsInput(UserId, id, before)), ct)).Unwrap();

    [McpServerTool(Name = "notes_get_page_version", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One saved version of a page, with its blocks.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<PageVersionDto> GetVersionAsync(Guid id, long number, CancellationToken ct = default) =>
        (await sender.Send(new GetPageVersionQuery(new GetPageVersionInput(UserId, id, number)), ct)).Unwrap();

    [McpServerTool(Name = "notes_restore_page_version", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Restores a page to a saved version. expectedVersion is the page's latest version number, which guards against overwriting a newer edit.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<PageDto> RestoreVersionAsync(Guid id, long number, long expectedVersion, CancellationToken ct = default) =>
        (await sender.Send(new RestorePageVersionCommand(new RestorePageVersionInput(UserId, id, number, expectedVersion)), ct)).Unwrap();

    [McpServerTool(Name = "notes_list_comments", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A page's comment threads with their replies.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<IReadOnlyList<CommentDto>> ListCommentsAsync(Guid pageId, CancellationToken ct = default) =>
        (await sender.Send(new GetPageCommentsQuery(new GetPageCommentsInput(UserId, pageId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_add_comment", OpenWorld = false, UseStructuredContent = true)]
    [Description("Starts a comment thread on a block of a page.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<CommentDto> AddCommentAsync(
        Guid pageId, [Description("The id of the block, from the page content.")] string blockId, string body,
        [Description("The text of the block the comment is about.")] string? quote = null, CancellationToken ct = default) =>
        (await sender.Send(new AddCommentCommand(new AddCommentInput(UserId, pageId, blockId, quote, body)), ct)).Unwrap();

    [McpServerTool(Name = "notes_reply_to_comment", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replies to a comment thread.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<CommentDto> ReplyAsync(Guid threadId, string body, CancellationToken ct = default) =>
        (await sender.Send(new ReplyToCommentCommand(new ReplyToCommentInput(UserId, threadId, body)), ct)).Unwrap();

    [McpServerTool(Name = "notes_edit_comment", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the body of a comment.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<CommentDto> EditCommentAsync(Guid id, string body, CancellationToken ct = default) =>
        (await sender.Send(new EditCommentCommand(new EditCommentInput(UserId, id, body)), ct)).Unwrap();

    [McpServerTool(Name = "notes_resolve_comment", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Resolves a comment thread, or reopens it with resolved=false.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<CommentDto> ResolveAsync(Guid id, bool resolved = true, CancellationToken ct = default) =>
        (await sender.Send(new SetCommentResolvedCommand(new SetCommentResolvedInput(UserId, id, resolved)), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_comment", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a reply, or a thread with its replies.")]
    [RequiresPermission(NotesPermissions.Pages.Update)]
    public async Task<bool> DeleteCommentAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCommentCommand(new DeleteCommentInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "notes_list_trash", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The pages in the trash.")]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    [RequiresPermission(NotesPermissions.Pages.Delete)]
    public async Task<IReadOnlyList<TrashItemDto>> ListTrashAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTrashQuery(new GetTrashInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_restore_from_trash", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings a page back from the trash, with the pages below it.")]
    [RequiresPermission(NotesPermissions.Pages.Delete)]
    public async Task<PageDto> RestoreAsync(Guid pageId, CancellationToken ct = default) =>
        (await sender.Send(new RestoreFromTrashCommand(new RestoreFromTrashInput(UserId, pageId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_from_trash", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a page in the trash for good, with what is below it; answers how many pages went. Cannot be undone.")]
    [RequiresPermission(NotesPermissions.Pages.Delete)]
    public async Task<int> DeleteForGoodAsync(Guid pageId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteFromTrashCommand(new DeleteFromTrashInput(UserId, pageId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_empty_trash", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes every page in the trash for good; answers how many pages went. Cannot be undone.")]
    [RequiresPermission(NotesPermissions.Pages.Delete)]
    public async Task<int> EmptyTrashAsync(CancellationToken ct = default) =>
        (await sender.Send(new DeleteFromTrashCommand(new DeleteFromTrashInput(UserId, null)), ct)).Unwrap();
}
