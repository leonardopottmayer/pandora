using System.Net.Mime;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLink;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.RemoveLink;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLinks;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AttachLibraryFile;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteAttachment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.EditComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.RankItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetProjectArchived;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UploadAttachment;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachmentContent;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAttachments;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetComments;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItemHistory;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItems;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProject;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetProjects;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>A work item by its key (PAN-12): its fields, history, discussion and attachments.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/items/{itemKey}")]
public sealed class ItemsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<WorkItemDto>]
    public async Task<IActionResult> GetAsync(string itemKey, CancellationToken ct)
        => (await sender.Send(new GetItemQuery(new GetItemInput(UserId, itemKey)), ct)).ToActionResult(errorMapper);

    /// <summary>Saves every field at once; a stale version gets 409.</summary>
    [HttpPut]
    [ProducesEnvelope<WorkItemDto>]
    public async Task<IActionResult> UpdateAsync(string itemKey, UpdateItemRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateItemCommand(new UpdateItemInput(UserId, itemKey, r.Version, r.ItemTypeId, r.ParentId, r.StateId,
            new WorkItemFields(r.Title, r.Description, r.AcceptanceCriteria, r.Priority, r.AssigneeId, r.StoryPoints, r.OriginalWork,
                r.RemainingWork, r.CompletedWork, r.StartDate, r.DueDate, r.TargetDate, r.Tags ?? []), r.Reason, r.Custom, r.IterationId, r.AreaId,
                r.ReleaseId)), ct)).ToActionResult(errorMapper);

    /// <summary>Puts the item right after afterKey and/or right before beforeKey; no version, no history.</summary>
    [HttpPost("rank")]
    [ProducesEnvelope<RankDto>]
    public async Task<IActionResult> RankAsync(string itemKey, RankItemRequest r, CancellationToken ct)
        => (await sender.Send(new RankItemCommand(new RankItemInput(UserId, itemKey, r.AfterKey, r.BeforeKey)), ct)).ToActionResult(errorMapper);

    [HttpDelete]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string itemKey, CancellationToken ct)
        => (await sender.Send(new DeleteItemCommand(new DeleteItemInput(UserId, itemKey)), ct)).ToActionResult(errorMapper);

    [HttpGet("history")]
    [ProducesEnvelope<IReadOnlyList<RevisionDto>>]
    public async Task<IActionResult> HistoryAsync(string itemKey, CancellationToken ct)
        => (await sender.Send(new GetItemHistoryQuery(new GetItemHistoryInput(UserId, itemKey)), ct)).ToActionResult(errorMapper);

    /// <summary>The item's links in both directions, each with its label from this item (blocks, blocked by).</summary>
    [HttpGet("links")]
    [ProducesEnvelope<IReadOnlyList<ItemLinkDto>>]
    public async Task<IActionResult> LinksAsync(string itemKey, CancellationToken ct)
        => (await sender.Send(new GetLinksQuery(new GetLinksInput(UserId, itemKey)), ct)).ToActionResult(errorMapper);

    /// <summary>Links the item to another item of the project; returns the item's links.</summary>
    [HttpPost("links")]
    [ProducesEnvelope<IReadOnlyList<ItemLinkDto>>]
    public async Task<IActionResult> AddLinkAsync(string itemKey, AddLinkRequest r, CancellationToken ct)
        => (await sender.Send(new AddLinkCommand(new AddLinkInput(UserId, itemKey, r.Kind, r.TargetKey)), ct)).ToActionResult(errorMapper);

    [HttpDelete("links")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> RemoveLinkAsync(string itemKey, [FromQuery] string kind, [FromQuery] string targetKey, CancellationToken ct)
        => (await sender.Send(new RemoveLinkCommand(new RemoveLinkInput(UserId, itemKey, kind, targetKey)), ct)).ToActionResult(errorMapper);

    [HttpGet("comments")]
    [ProducesEnvelope<IReadOnlyList<CommentDto>>]
    public async Task<IActionResult> CommentsAsync(string itemKey, CancellationToken ct)
        => (await sender.Send(new GetCommentsQuery(new GetCommentsInput(UserId, itemKey)), ct)).ToActionResult(errorMapper);

    [HttpPost("comments")]
    [ProducesEnvelope<CommentDto>]
    public async Task<IActionResult> AddCommentAsync(string itemKey, CommentRequest r, CancellationToken ct)
        => (await sender.Send(new AddCommentCommand(new AddCommentInput(UserId, itemKey, r.Body)), ct)).ToActionResult(errorMapper);

    [HttpPut("comments/{commentId:guid}")]
    [ProducesEnvelope<CommentDto>]
    public async Task<IActionResult> EditCommentAsync(string itemKey, Guid commentId, CommentRequest r, CancellationToken ct)
        => (await sender.Send(new EditCommentCommand(new EditCommentInput(UserId, itemKey, commentId, r.Body)), ct)).ToActionResult(errorMapper);

    [HttpDelete("comments/{commentId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteCommentAsync(string itemKey, Guid commentId, CancellationToken ct)
        => (await sender.Send(new DeleteCommentCommand(new DeleteCommentInput(UserId, itemKey, commentId)), ct)).ToActionResult(errorMapper);

    [HttpGet("attachments")]
    [ProducesEnvelope<IReadOnlyList<AttachmentDto>>]
    public async Task<IActionResult> AttachmentsAsync(string itemKey, CancellationToken ct)
        => (await sender.Send(new GetAttachmentsQuery(new GetAttachmentsInput(UserId, itemKey)), ct)).ToActionResult(errorMapper);

    /// <summary>Attaches a file (any type, up to 25 MB).</summary>
    [HttpPost("attachments")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ItemAttachment.MaxSizeBytes + 1024 * 1024)]
    [ProducesEnvelope<AttachmentDto>]
    public async Task<IActionResult> UploadAsync(string itemKey, IFormFile file, CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        return (await sender.Send(new UploadAttachmentCommand(new UploadAttachmentInput(UserId, itemKey, file.FileName, contentType, ms.ToArray())), ct))
            .ToActionResult(errorMapper);
    }

    /// <summary>Attaches a file already in the user's library, without copying it.</summary>
    [HttpPost("attachments/from-library")]
    [ProducesEnvelope<AttachmentDto>]
    public async Task<IActionResult> AttachFromLibraryAsync(string itemKey, [FromBody] AttachLibraryFileRequest request, CancellationToken ct)
        => (await sender.Send(new AttachLibraryFileCommand(new AttachLibraryFileInput(UserId, itemKey, request.LibraryFileId)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Serves an attachment's bytes inline, with its content type and file name.</summary>
    [HttpGet("attachments/{attachmentId:guid}")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public async Task<IActionResult> DownloadAsync(string itemKey, Guid attachmentId, CancellationToken ct)
    {
        var result = await sender.Send(new GetAttachmentContentQuery(new GetAttachmentContentInput(UserId, itemKey, attachmentId)), ct);
        if (result.IsFailure)
        {
            var error = result.Errors[0];
            return StatusCode(errorMapper.MapToStatusCode(error.Type), errorMapper.Map(error));
        }

        var content = result.Value!;
        Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = content.FileName }.ToString();
        return File(content.Content, content.ContentType);
    }

    [HttpDelete("attachments/{attachmentId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAttachmentAsync(string itemKey, Guid attachmentId, CancellationToken ct)
        => (await sender.Send(new DeleteAttachmentCommand(new DeleteAttachmentInput(UserId, itemKey, attachmentId)), ct)).ToActionResult(errorMapper);

    public sealed record AttachLibraryFileRequest(Guid LibraryFileId);
}
