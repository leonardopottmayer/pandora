using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveArea;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateArea;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetAreas;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>A project's area tree (Backend › Identity). Reading needs a reader; everything else, an admin.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/areas")]
public sealed class AreasController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<AreaDto>>]
    public async Task<IActionResult> ListAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetAreasQuery(new GetAreasInput(UserId, key)), ct)).ToActionResult(errorMapper);

    /// <summary>Appends an area to a node's children or to the top.</summary>
    [HttpPost]
    [ProducesEnvelope<AreaDto>]
    public async Task<IActionResult> CreateAsync(string key, CreateAreaRequest r, CancellationToken ct)
        => (await sender.Send(new CreateAreaCommand(new CreateAreaInput(UserId, key, r.ParentId, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<AreaDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid id, UpdateAreaRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateAreaCommand(new UpdateAreaInput(UserId, key, id, r.Name)), ct)).ToActionResult(errorMapper);

    /// <summary>Moves an area with its subtree; returns the whole tree.</summary>
    [HttpPost("{id:guid}/move")]
    [ProducesEnvelope<IReadOnlyList<AreaDto>>]
    public async Task<IActionResult> MoveAsync(string key, Guid id, MoveAreaRequest r, CancellationToken ct)
        => (await sender.Send(new MoveAreaCommand(new MoveAreaInput(UserId, key, id, r.ParentId, r.Position)), ct)).ToActionResult(errorMapper);

    /// <summary>Deletes an area with its subtree; its items are left without an area.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteAreaCommand(new DeleteAreaInput(UserId, key, id)), ct)).ToActionResult(errorMapper);
}
