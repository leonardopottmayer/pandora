using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateProject;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteProject;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetProjects;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateProject;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: projects inside positions, or personal ones.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/projects")]
public sealed class ProjectsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<ProjectDto>>]
    public async Task<IActionResult> ListAsync([FromQuery] Guid? positionId = null, CancellationToken ct = default)
        => (await sender.Send(new GetProjectsQuery(new GetProjectsInput(UserId, positionId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<ProjectDto>]
    public async Task<IActionResult> CreateAsync(ProjectRequest r, CancellationToken ct)
        => (await sender.Send(new CreateProjectCommand(new CreateProjectInput(UserId, r.PositionId, r.Name, r.Context, r.Role, r.Summary, r.Impact, r.StartDate, r.EndDate, r.Url, r.RepositoryUrl, r.NotesPageId, r.TechnologyIds)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<ProjectDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, ProjectRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateProjectCommand(new UpdateProjectInput(UserId, id, r.PositionId, r.Name, r.Context, r.Role, r.Summary, r.Impact, r.StartDate, r.EndDate, r.Url, r.RepositoryUrl, r.NotesPageId, r.TechnologyIds)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteProjectCommand(new DeleteProjectInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
