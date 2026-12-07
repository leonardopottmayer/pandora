using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CloseSprint;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.MoveIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetCapacity;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.StartSprint;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateIteration;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetIterations;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSprint;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Controllers;

/// <summary>
/// A project's iteration tree and its sprints: starting and closing them, and the members' capacity. Reading needs a
/// reader; everything else, an admin.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/iterations")]
public sealed class IterationsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<IterationDto>>]
    public async Task<IActionResult> ListAsync(string key, CancellationToken ct)
        => (await sender.Send(new GetIterationsQuery(new GetIterationsInput(UserId, key)), ct)).ToActionResult(errorMapper);

    /// <summary>Appends an iteration to a node's children or to the top; with both dates it is a sprint.</summary>
    [HttpPost]
    [ProducesEnvelope<IterationDto>]
    public async Task<IActionResult> CreateAsync(string key, CreateIterationRequest r, CancellationToken ct)
        => (await sender.Send(new CreateIterationCommand(new CreateIterationInput(
            UserId, key, r.ParentId, r.Name, r.StartDate, r.EndDate, r.Goal)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<IterationDto>]
    public async Task<IActionResult> UpdateAsync(string key, Guid id, UpdateIterationRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateIterationCommand(new UpdateIterationInput(
            UserId, key, id, r.Name, r.StartDate, r.EndDate, r.Goal, r.DaysOff ?? [])), ct)).ToActionResult(errorMapper);

    /// <summary>Moves an iteration with its subtree; returns the whole tree.</summary>
    [HttpPost("{id:guid}/move")]
    [ProducesEnvelope<IReadOnlyList<IterationDto>>]
    public async Task<IActionResult> MoveAsync(string key, Guid id, MoveIterationRequest r, CancellationToken ct)
        => (await sender.Send(new MoveIterationCommand(new MoveIterationInput(UserId, key, id, r.ParentId, r.Position)), ct))
            .ToActionResult(errorMapper);

    /// <summary>Deletes an iteration with its subtree; its items go back to the backlog.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteIterationCommand(new DeleteIterationInput(UserId, key, id)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/start")]
    [ProducesEnvelope<IterationDto>]
    public async Task<IActionResult> StartAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new StartSprintCommand(new StartSprintInput(UserId, key, id)), ct)).ToActionResult(errorMapper);

    /// <summary>Closes a sprint; its unfinished items go to moveTo (null: the backlog).</summary>
    [HttpPost("{id:guid}/close")]
    [ProducesEnvelope<CloseSprintResultDto>]
    public async Task<IActionResult> CloseAsync(string key, Guid id, CloseSprintRequest r, CancellationToken ct)
        => (await sender.Send(new CloseSprintCommand(new CloseSprintInput(UserId, key, id, r.MoveTo)), ct)).ToActionResult(errorMapper);

    [HttpGet("{id:guid}/sprint")]
    [ProducesEnvelope<SprintDto>]
    public async Task<IActionResult> SprintAsync(string key, Guid id, CancellationToken ct)
        => (await sender.Send(new GetSprintQuery(new GetSprintInput(UserId, key, id)), ct)).ToActionResult(errorMapper);

    /// <summary>Replaces the sprint's capacity list (project members only).</summary>
    [HttpPut("{id:guid}/capacity")]
    [ProducesEnvelope<SprintDto>]
    public async Task<IActionResult> SetCapacityAsync(string key, Guid id, IReadOnlyList<CapacityRequest> r, CancellationToken ct)
        => (await sender.Send(new SetCapacityCommand(new SetCapacityInput(
            UserId, key, id, [.. r.Select(c => new CapacityEntry(c.UserId, c.HoursPerDay, c.DaysOff ?? []))])), ct)).ToActionResult(errorMapper);
}
