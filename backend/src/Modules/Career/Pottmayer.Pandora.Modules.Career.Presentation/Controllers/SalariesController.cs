using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateSalary;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteSalary;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetSalaries;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateSalary;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: each position's salary history. Private: hidden by privacy mode, never sent to AI.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/salaries")]
public sealed class SalariesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<SalaryDto>>]
    public async Task<IActionResult> ListAsync([FromQuery] Guid? positionId = null, CancellationToken ct = default)
        => (await sender.Send(new GetSalariesQuery(new GetSalariesInput(UserId, positionId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<SalaryDto>]
    public async Task<IActionResult> CreateAsync(CreateSalaryRequest r, CancellationToken ct)
        => (await sender.Send(new CreateSalaryCommand(new CreateSalaryInput(UserId, r.PositionId, r.EffectiveFrom, r.Amount, r.Currency, r.Period, r.Benefits, r.Note)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<SalaryDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateSalaryRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateSalaryCommand(new UpdateSalaryInput(UserId, id, r.EffectiveFrom, r.Amount, r.Currency, r.Period, r.Benefits, r.Note)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteSalaryCommand(new DeleteSalaryInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
