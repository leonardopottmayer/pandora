using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.AddEntry;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.CreateGoal;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteEntry;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteGoal;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.SetGoalArchived;
using Pottmayer.Pandora.Modules.Goals.Application.Commands.UpdateGoal;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetEntries;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetGoals;
using Pottmayer.Pandora.Modules.Goals.Application.Queries.GetSources;
using Pottmayer.Pandora.Modules.Goals.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Goals.Presentation.Controllers;

/// <summary>The user's goals and the entries logged on them.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/goals")]
public sealed class GoalsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<GoalDto>>]
    public async Task<IActionResult> GetAsync([FromQuery] bool archived = false, CancellationToken ct = default)
        => (await sender.Send(new GetGoalsQuery(new GetGoalsInput(UserId, archived)), ct)).ToActionResult(errorMapper);

    /// <summary>What a goal can follow in Finances (G2), each source empty when the user cannot read it.</summary>
    [HttpGet("sources")]
    [ProducesEnvelope<GoalSourceOptions>]
    public async Task<IActionResult> GetSourcesAsync(CancellationToken ct)
        => (await sender.Send(new GetSourcesQuery(new GetSourcesInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<GoalDto>]
    public async Task<IActionResult> CreateAsync(CreateGoalRequest r, CancellationToken ct)
        => (await sender.Send(new CreateGoalCommand(new CreateGoalInput(
            UserId, r.Name, r.Kind, r.Shape, r.Rule, r.Period, r.Unit, r.Color, r.Icon, r.Weekdays, r.Pace, r.Display, r.Deadline,
            r.Target, r.TargetMax, r.Source, r.SourceRef, r.Currency, r.ReminderTimes, r.QuickValues)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<GoalDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateGoalRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateGoalCommand(new UpdateGoalInput(
            UserId, id, r.Name, r.Unit, r.Color, r.Icon, r.Weekdays, r.Pace, r.Display, r.Deadline, r.Target, r.TargetMax,
            r.TargetFrom, r.ReminderTimes, r.QuickValues)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/archive")]
    [ProducesEnvelope<GoalDto>]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetGoalArchivedCommand(new SetGoalArchivedInput(UserId, id, true)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/unarchive")]
    [ProducesEnvelope<GoalDto>]
    public async Task<IActionResult> UnarchiveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetGoalArchivedCommand(new SetGoalArchivedInput(UserId, id, false)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteGoalCommand(new DeleteGoalInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpGet("entries")]
    [ProducesEnvelope<IReadOnlyList<GoalEntryDto>>]
    public async Task<IActionResult> GetEntriesAsync(
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] Guid? goalId = null, CancellationToken ct = default)
        => (await sender.Send(new GetEntriesQuery(new GetEntriesInput(UserId, from, to, goalId)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/entries")]
    [ProducesEnvelope<GoalEntryDto>]
    public async Task<IActionResult> AddEntryAsync(Guid id, AddEntryRequest r, CancellationToken ct)
        => (await sender.Send(new AddEntryCommand(new AddEntryInput(UserId, id, r.OccurredOn, r.OccurredAt, r.Value, r.Note)), ct))
            .ToActionResult(errorMapper);

    [HttpDelete("{id:guid}/entries/{entryId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteEntryAsync(Guid id, Guid entryId, CancellationToken ct)
        => (await sender.Send(new DeleteEntryCommand(new DeleteEntryInput(UserId, id, entryId)), ct)).ToActionResult(errorMapper);
}
