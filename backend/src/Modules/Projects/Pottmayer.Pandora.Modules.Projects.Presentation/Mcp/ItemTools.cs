using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.BulkEditItems;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AttachLibraryFile;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteAttachment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.EditComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachments;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetComments;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItemHistory;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItems;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>
/// Work items, their discussion and attachments, as MCP tools. Rich text goes in and out as plain text: a line per
/// paragraph, with <c>#</c> headings and <c>-</c> or <c>1.</c> lists.
/// </summary>
[McpServerToolType]
public sealed class ItemTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string TextHint = "Plain text: one line per paragraph; # for headings, - or 1. for lists.";

    private const string ReasonHint = "One of the reasons of the transition into the state, from the type's transitions in projects_get_project.";

    private const string IterationHint = "The iteration (sprint) id, from projects_list_iterations; it must not be closed.";

    private const string AreaHint = "The area id, from projects_list_areas.";

    private const string ReleaseHint = "The release id, from projects_list_releases.";

    private const string CustomHint = "Custom field values keyed by field id, from the type's fields in projects_get_project.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_list_items", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a project's items by number, without their text. Build the tree from parentId. Filter by type or by parent to narrow it.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<WorkItemSummaryDto>> ListAsync(
        [Description("The project key, such as PAN.")] string projectKey, Guid? itemTypeId = null,
        [Description("Only the children of this item (its id).")] Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetItemsQuery(new GetItemsInput(UserId, projectKey, itemTypeId, parentId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_item", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads an item in full by its key (PAN-12). descriptionText and acceptanceCriteriaText hold its text.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<WorkItemDto> GetAsync(string itemKey, CancellationToken ct = default) =>
        (await sender.Send(new GetItemQuery(new GetItemInput(UserId, itemKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_create_item", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a work item. Take itemTypeId (and stateId, if not the first state) from projects_get_project; the parent's type must be one the item's type allows.")]
    [RequiresPermission(ProjectsPermissions.Items.Create)]
    public async Task<WorkItemDto> CreateAsync(
        string projectKey, Guid itemTypeId, string title,
        [Description("The parent item's key (PAN-3).")] string? parentKey = null,
        [Description("Null starts the item in its type's first state.")] Guid? stateId = null,
        [Description(TextHint)] string? description = null,
        [Description(TextHint)] string? acceptanceCriteria = null,
        [Description("1 (highest) to 4.")] short? priority = null,
        decimal? storyPoints = null, decimal? originalWork = null, decimal? remainingWork = null, decimal? completedWork = null,
        DateOnly? startDate = null, DateOnly? dueDate = null, DateOnly? targetDate = null, string[]? tags = null,
        [Description(ReasonHint)] string? reason = null,
        [Description(CustomHint)] Dictionary<Guid, JsonElement>? custom = null,
        [Description(IterationHint)] Guid? iterationId = null,
        [Description(AreaHint)] Guid? areaId = null,
        [Description(ReleaseHint)] Guid? releaseId = null,
        CancellationToken ct = default)
    {
        var parentId = parentKey is null ? null : (Guid?)(await GetItemAsync(parentKey, ct)).Id;
        var fields = new WorkItemFields(title, Blocks(description), Blocks(acceptanceCriteria), priority, null, storyPoints, originalWork,
            remainingWork, completedWork, startDate, dueDate, targetDate, tags ?? []);
        return (await sender.Send(new CreateItemCommand(new CreateItemInput(UserId, projectKey, itemTypeId, parentId, stateId, fields, reason, custom, iterationId, areaId, releaseId)), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_update_item", OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes an item: only the arguments given change, the rest stays. Moves it to another state, parent or type, edits its text, estimates, dates or tags. Every change goes to its history.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<WorkItemDto> UpdateAsync(
        string itemKey, string? title = null,
        [Description("A state of the item's type, from projects_get_project. Give it too when changing the type.")] Guid? stateId = null,
        Guid? itemTypeId = null,
        [Description("The new parent's key (PAN-3); an empty string takes the item out of its parent.")] string? parentKey = null,
        [Description(TextHint + " An empty string clears it.")] string? description = null,
        [Description(TextHint + " An empty string clears it.")] string? acceptanceCriteria = null,
        [Description("1 (highest) to 4.")] short? priority = null,
        decimal? storyPoints = null, decimal? originalWork = null, decimal? remainingWork = null, decimal? completedWork = null,
        DateOnly? startDate = null, DateOnly? dueDate = null, DateOnly? targetDate = null,
        [Description("Replaces every tag; an empty list clears them.")] string[]? tags = null,
        [Description(ReasonHint + " Without a state change, leaving it out keeps the current reason.")] string? reason = null,
        [Description(CustomHint + " Only the fields given change; null clears one.")] Dictionary<Guid, JsonElement>? custom = null,
        [Description(IterationHint + " An empty string puts the item back in the backlog.")] string? iterationId = null,
        [Description(AreaHint + " An empty string clears it.")] string? areaId = null,
        [Description(ReleaseHint + " An empty string clears it.")] string? releaseId = null,
        CancellationToken ct = default)
    {
        var item = await GetItemAsync(itemKey, ct);
        var parentId = parentKey switch
        {
            null => item.ParentId,
            "" => null,
            _ => (await GetItemAsync(parentKey, ct)).Id,
        };
        var fields = new WorkItemFields(
            title ?? item.Title,
            description is null ? item.Description : Blocks(description),
            acceptanceCriteria is null ? item.AcceptanceCriteria : Blocks(acceptanceCriteria),
            priority ?? item.Priority, item.AssigneeId, storyPoints ?? item.StoryPoints, originalWork ?? item.OriginalWork,
            remainingWork ?? item.RemainingWork, completedWork ?? item.CompletedWork, startDate ?? item.StartDate,
            dueDate ?? item.DueDate, targetDate ?? item.TargetDate, tags ?? [.. item.Tags]);
        return (await sender.Send(new UpdateItemCommand(new UpdateItemInput(
            UserId, itemKey, item.Version, itemTypeId ?? item.ItemTypeId, parentId, stateId ?? item.StateId, fields, reason, custom,
            OrKeep(iterationId, item.IterationId), OrKeep(areaId, item.AreaId), OrKeep(releaseId, item.ReleaseId))), ct)).Unwrap();
    }

    [McpServerTool(Name = "projects_bulk_edit", OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes up to 500 items of a project at once, all or nothing: every item passes the same checks as projects_update_item (workflow, parent, closed iteration, custom fields of its type) before any changes. Only the arguments given change. Each changed item gets one history entry; items that already have the values are skipped. Returns how many changed.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<BulkEditResultDto> BulkEditAsync(
        string projectKey, [Description("The items' keys, such as PAN-12.")] string[] itemKeys,
        [Description("A state of the items' type (they must share a type), reached through the workflow.")] Guid? stateId = null,
        [Description(ReasonHint)] string? reason = null,
        [Description("A project member's user id.")] Guid? assigneeId = null,
        [Description(IterationHint)] Guid? iterationId = null,
        [Description(AreaHint)] Guid? areaId = null,
        [Description(ReleaseHint)] Guid? releaseId = null,
        [Description("1 (highest) to 4.")] short? priority = null,
        [Description("The new parent's key (PAN-3).")] string? parentKey = null,
        string[]? addTags = null, string[]? removeTags = null,
        [Description(CustomHint + " Every item's type must have the field; null clears one.")] Dictionary<Guid, JsonElement>? custom = null,
        [Description("Fields to empty: assignee, iteration, area, release, parent, priority.")] string[]? clear = null,
        CancellationToken ct = default) =>
        (await sender.Send(new BulkEditItemsCommand(new BulkEditItemsInput(UserId, projectKey, itemKeys,
            new BulkChanges(stateId, reason, assigneeId, iterationId, areaId, releaseId, priority, parentKey, addTags, removeTags, custom),
            clear)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_item", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an item with its comments, history and attachments. Refused while it has children. Prefer moving it to a removed state unless the user asked to delete.")]
    [RequiresPermission(ProjectsPermissions.Items.Delete)]
    public async Task<bool> DeleteAsync(string itemKey, CancellationToken ct = default) =>
        (await sender.Send(new DeleteItemCommand(new DeleteItemInput(UserId, itemKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_get_item_history", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads an item's history, newest first: who changed which field, from what to what, and when.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<RevisionDto>> HistoryAsync(string itemKey, CancellationToken ct = default) =>
        (await sender.Send(new GetItemHistoryQuery(new GetItemHistoryInput(UserId, itemKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_list_comments", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads an item's discussion, oldest first; bodyText holds each comment's text.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<CommentDto>> CommentsAsync(string itemKey, CancellationToken ct = default) =>
        (await sender.Send(new GetCommentsQuery(new GetCommentsInput(UserId, itemKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_add_comment", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a comment to an item's discussion.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<CommentDto> AddCommentAsync(string itemKey, [Description(TextHint)] string text, CancellationToken ct = default) =>
        (await sender.Send(new AddCommentCommand(new AddCommentInput(UserId, itemKey, RichText.FromText(text))), ct)).Unwrap();

    [McpServerTool(Name = "projects_edit_comment", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the text of one of the user's comments.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<CommentDto> EditCommentAsync(string itemKey, Guid commentId, [Description(TextHint)] string text, CancellationToken ct = default) =>
        (await sender.Send(new EditCommentCommand(new EditCommentInput(UserId, itemKey, commentId, RichText.FromText(text))), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_comment", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a comment; it stays in the thread without its text.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<bool> DeleteCommentAsync(string itemKey, Guid commentId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCommentCommand(new DeleteCommentInput(UserId, itemKey, commentId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_list_attachments", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the files attached to an item. To attach one, POST it as multipart (field file) to /api/v1/projects/items/{itemKey}/attachments with the API key; to read one, GET /api/v1/projects/items/{itemKey}/attachments/{id}.")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<AttachmentDto>> AttachmentsAsync(string itemKey, CancellationToken ct = default) =>
        (await sender.Send(new GetAttachmentsQuery(new GetAttachmentsInput(UserId, itemKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_attach_library_file", OpenWorld = false, UseStructuredContent = true)]
    [Description("Attaches a file already in the library (files_list_library_files) to an item, without copying it.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<AttachmentDto> AttachLibraryFileAsync(string itemKey, Guid libraryFileId, CancellationToken ct = default) =>
        (await sender.Send(new AttachLibraryFileCommand(new AttachLibraryFileInput(UserId, itemKey, libraryFileId)), ct)).Unwrap();

    [McpServerTool(Name = "projects_delete_attachment", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a file attached to an item; the file stays in the library.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<bool> DeleteAttachmentAsync(string itemKey, Guid attachmentId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAttachmentCommand(new DeleteAttachmentInput(UserId, itemKey, attachmentId)), ct)).Unwrap();

    private async Task<WorkItemDto> GetItemAsync(string itemKey, CancellationToken ct) =>
        (await sender.Send(new GetItemQuery(new GetItemInput(UserId, itemKey)), ct)).Unwrap();

    /// <summary>An id argument of an update: null keeps the current value, an empty string clears it.</summary>
    private static Guid? OrKeep(string? value, Guid? current) => value switch { null => current, "" => null, _ => Guid.Parse(value) };

    private static string? Blocks(string? text) => string.IsNullOrWhiteSpace(text) ? null : RichText.FromText(text);
}
