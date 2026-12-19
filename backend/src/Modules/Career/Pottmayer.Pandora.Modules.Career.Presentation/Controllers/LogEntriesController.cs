using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogEntry;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteLogEntry;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetLogEntries;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateLogEntry;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: the log of the day's work.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/log-entries")]
public sealed class LogEntriesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<LogEntryDto>>]
    public async Task<IActionResult> ListAsync([FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null, [FromQuery] Guid? projectId = null, [FromQuery] string? kind = null, CancellationToken ct = default)
        => (await sender.Send(new GetLogEntriesQuery(new GetLogEntriesInput(UserId, from, to, projectId, kind)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<LogEntryDto>]
    public async Task<IActionResult> CreateAsync(CreateLogEntryRequest r, CancellationToken ct)
        => (await sender.Send(new CreateLogEntryCommand(new CreateLogEntryInput(UserId, r.OccurredOn, r.Kind, r.Text, r.PositionId, r.ProjectId, r.TechnologyIds)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<LogEntryDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateLogEntryRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateLogEntryCommand(new UpdateLogEntryInput(UserId, id, r.OccurredOn, r.Kind, r.Text, r.PositionId, r.ProjectId, r.TechnologyIds)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteLogEntryCommand(new DeleteLogEntryInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
