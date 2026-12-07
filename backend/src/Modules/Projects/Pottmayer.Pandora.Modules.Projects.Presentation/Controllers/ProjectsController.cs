using System.Net.Mime;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.BulkEditItems;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteAttachment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteComment;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteItem;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteProject;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.EditComment;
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
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBacklog;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItems;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetMembers;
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

/// <summary>The user's projects, their process, and creating items in them.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects")]
public sealed class ProjectsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<ProjectDto>>]
    public async Task<IActionResult> ListAsync([FromQuery] bool archived = false, CancellationToken ct = default)
        => (await sender.Send(new GetProjectsQuery(new GetProjectsInput(UserId, archived)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<ProjectDto>]
    public async Task<IActionResult> CreateAsync(CreateProjectRequest r, CancellationToken ct)
        => (await sender.Send(new CreateProjectCommand(new CreateProjectInput(UserId, r.Key, r.Name, r.Description, r.Template)), ct))
            .ToActionResult(errorMapper);

    /// <summary>A project with its process: levels, item types and their states.</summary>
    [HttpGet("{key}")]
    [ProducesEnvelope<ProjectDetailDto>]
    public async Task<IActionResult> GetAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetProjectQuery(new GetProjectInput(UserId, key)), ct)).ToActionResult(errorMapper);

    [HttpPut("{key}")]
    [ProducesEnvelope<ProjectDto>]
    public async Task<IActionResult> UpdateAsync(string key, UpdateProjectRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateProjectCommand(new UpdateProjectInput(UserId, key, r.Name, r.Description, r.Key)), ct))
            .ToActionResult(errorMapper);

    [HttpPost("{key}/archive")]
    [ProducesEnvelope<ProjectDto>]
    public async Task<IActionResult> ArchiveAsync(string key, CancellationToken ct)
        => (await sender.Send(new SetProjectArchivedCommand(new SetProjectArchivedInput(UserId, key, true)), ct)).ToActionResult(errorMapper);

    [HttpPost("{key}/unarchive")]
    [ProducesEnvelope<ProjectDto>]
    public async Task<IActionResult> UnarchiveAsync(string key, CancellationToken ct)
        => (await sender.Send(new SetProjectArchivedCommand(new SetProjectArchivedInput(UserId, key, false)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{key}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, CancellationToken ct)
        => (await sender.Send(new DeleteProjectCommand(new DeleteProjectInput(UserId, key)), ct)).ToActionResult(errorMapper);

    /// <summary>The project's items, by number; the tree comes from each item's parentId.</summary>
    [HttpGet("{key}/items")]
    [ProducesEnvelope<IReadOnlyList<WorkItemSummaryDto>>]
    public async Task<IActionResult> ListItemsAsync(
        string key, [FromQuery] Guid? typeId = null, [FromQuery] Guid? parentId = null, CancellationToken ct = default)
        => (await sender.Send(new GetItemsQuery(new GetItemsInput(UserId, key, typeId, parentId)), ct)).ToActionResult(errorMapper);

    [HttpPost("{key}/items")]
    [ProducesEnvelope<WorkItemDto>]
    public async Task<IActionResult> CreateItemAsync(string key, CreateItemRequest r, CancellationToken ct)
        => (await sender.Send(new CreateItemCommand(new CreateItemInput(UserId, key, r.ItemTypeId, r.ParentId, r.StateId, new WorkItemFields(
            r.Title, r.Description, r.AcceptanceCriteria, r.Priority, r.AssigneeId, r.StoryPoints, r.OriginalWork, r.RemainingWork,
            r.CompletedWork, r.StartDate, r.DueDate, r.TargetDate, r.Tags ?? []), r.Reason, r.Custom, r.IterationId, r.AreaId, r.ReleaseId)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Changes up to 500 items at once, all or nothing; returns how many changed.</summary>
    [HttpPost("{key}/items/bulk")]
    [ProducesEnvelope<BulkEditResultDto>]
    public async Task<IActionResult> BulkEditAsync(string key, BulkEditRequest r, CancellationToken ct)
        => (await sender.Send(new BulkEditItemsCommand(new BulkEditItemsInput(UserId, key, r.ItemKeys ?? [], r.Changes ?? new BulkChanges(), r.Clear)), ct))
            .ToActionResult(errorMapper);

    /// <summary>
    /// A backlog level's items by rank. Completed items show only with showCompleted; iterationId filters by
    /// iteration, and <c>none</c> keeps the items in no iteration.
    /// </summary>
    [HttpGet("{key}/backlogs/{levelId:guid}")]
    [ProducesEnvelope<BacklogDto>]
    public async Task<IActionResult> BacklogAsync(
        string key, Guid levelId, [FromQuery] bool showCompleted = false, [FromQuery] string? iterationId = null, CancellationToken ct = default)
        => (await sender.Send(new GetBacklogQuery(new GetBacklogInput(UserId, key, levelId, showCompleted,
            Guid.TryParse(iterationId, out var id) ? id : null, string.Equals(iterationId, "none", StringComparison.OrdinalIgnoreCase))), ct))
            .ToActionResult(errorMapper);

    /// <summary>The project's members with their roles (for capacity rows).</summary>
    [HttpGet("{key}/members")]
    [ProducesEnvelope<IReadOnlyList<MemberDto>>]
    public async Task<IActionResult> MembersAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetMembersQuery(new GetMembersInput(UserId, key)), ct)).ToActionResult(errorMapper);
}
