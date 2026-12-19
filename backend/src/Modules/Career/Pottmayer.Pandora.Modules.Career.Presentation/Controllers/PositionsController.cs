using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreatePosition;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeletePosition;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetPositions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdatePosition;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: positions held at the user's companies.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/positions")]
public sealed class PositionsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<PositionDto>>]
    public async Task<IActionResult> ListAsync([FromQuery] Guid? companyId = null, CancellationToken ct = default)
        => (await sender.Send(new GetPositionsQuery(new GetPositionsInput(UserId, companyId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<PositionDto>]
    public async Task<IActionResult> CreateAsync(PositionRequest r, CancellationToken ct)
        => (await sender.Send(new CreatePositionCommand(new CreatePositionInput(UserId, r.CompanyId, r.Title, r.EmploymentType, r.WorkMode, r.StartDate, r.EndDate, r.Summary, r.NotesPageId, r.TechnologyIds)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<PositionDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, PositionRequest r, CancellationToken ct)
        => (await sender.Send(new UpdatePositionCommand(new UpdatePositionInput(UserId, id, r.CompanyId, r.Title, r.EmploymentType, r.WorkMode, r.StartDate, r.EndDate, r.Summary, r.NotesPageId, r.TechnologyIds)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeletePositionCommand(new DeletePositionInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
