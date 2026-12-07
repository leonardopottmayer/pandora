using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateRelease;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteRelease;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateRelease;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetReleases;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>A project's releases. Reading needs a reader; everything else, an admin.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/releases")]
public sealed class ReleasesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<ReleaseDto>>]
    public async Task<IActionResult> ListAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetReleasesQuery(new GetReleasesInput(UserId, key)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<ReleaseDto>]
    public async Task<IActionResult> CreateAsync(string key, ReleaseRequest r, CancellationToken ct)
        => (await sender.Send(new CreateReleaseCommand(new CreateReleaseInput(UserId, key, r.Name, r.TargetDate, r.State, r.Description)), ct))
            .ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<ReleaseDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid id, ReleaseRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateReleaseCommand(new UpdateReleaseInput(UserId, key, id, r.Name, r.TargetDate, r.State, r.Description)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Deletes a release; its items are left without one.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteReleaseCommand(new DeleteReleaseInput(UserId, key, id)), ct)).ToActionResult(errorMapper);
}
