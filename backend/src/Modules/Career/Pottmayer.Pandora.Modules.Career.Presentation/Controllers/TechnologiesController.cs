using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateTechnology;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteTechnology;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetTechnologies;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateTechnology;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: technologies, with where they were used and for how long.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/technologies")]
public sealed class TechnologiesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<TechnologyDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct = default)
        => (await sender.Send(new GetTechnologiesQuery(new GetTechnologiesInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<TechnologyDto>]
    public async Task<IActionResult> CreateAsync(CreateTechnologyRequest r, CancellationToken ct)
        => (await sender.Send(new CreateTechnologyCommand(new CreateTechnologyInput(UserId, r.Name, r.Category)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<TechnologyDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateTechnologyRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateTechnologyCommand(new UpdateTechnologyInput(UserId, id, r.Name, r.Category)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteTechnologyCommand(new DeleteTechnologyInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
