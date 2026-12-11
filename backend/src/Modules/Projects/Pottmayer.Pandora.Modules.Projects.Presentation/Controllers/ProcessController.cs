using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddState;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateLevel;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateType;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteLevel;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteState;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteType;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderLevels;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderStates;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderTypes;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.SetTransitions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateLevel;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateState;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateType;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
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
/// The process editor of a project, for its admins: backlog levels, item types, workflow states and transitions.
/// Reading the whole process is <c>GET projects/{key}</c>.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/projects/{key}/process")]
public sealed class ProcessController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>Adds a portfolio level right above the requirement level.</summary>
    [HttpPost("levels")]
    [ProducesEnvelope<BacklogLevelDto>]
    public async Task<IActionResult> CreateLevelAsync(string key, LevelRequest r, CancellationToken ct)
        => (await sender.Send(new CreateLevelCommand(new CreateLevelInput(UserId, key, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpPut("levels/{levelId:guid}")]
    [ProducesEnvelope<BacklogLevelDto>]
    public async Task<IActionResult> UpdateLevelAsync(string key, Guid levelId, LevelRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateLevelCommand(new UpdateLevelInput(UserId, key, levelId, r.Name)), ct)).ToActionResult(errorMapper);

    /// <summary>Orders the portfolio levels, top first.</summary>
    [HttpPut("levels/order")]
    [ProducesEnvelope<IReadOnlyList<BacklogLevelDto>>]
    public async Task<IActionResult> ReorderLevelsAsync(string key, OrderRequest r, CancellationToken ct)
        => (await sender.Send(new ReorderLevelsCommand(new ReorderLevelsInput(UserId, key, r.Ids)), ct)).ToActionResult(errorMapper);

    [HttpDelete("levels/{levelId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteLevelAsync(string key, Guid levelId, CancellationToken ct)
        => (await sender.Send(new DeleteLevelCommand(new DeleteLevelInput(UserId, key, levelId)), ct)).ToActionResult(errorMapper);

    /// <summary>Adds a type with the states New, Active, Resolved and Closed and no transitions.</summary>
    [HttpPost("types")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> CreateTypeAsync(string key, CreateTypeRequest r, CancellationToken ct)
        => (await sender.Send(new CreateTypeCommand(new CreateTypeInput(
            UserId, key, r.BacklogLevelId, r.Name, r.Icon, r.Color, r.AllowedParentTypeIds ?? [], r.DescriptionTemplate,
            r.HiddenSystemFields ?? [])), ct)).ToActionResult(errorMapper);

    [HttpPut("types/{typeId:guid}")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> UpdateTypeAsync(string key, Guid typeId, UpdateTypeRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateTypeCommand(new UpdateTypeInput(
            UserId, key, typeId, r.BacklogLevelId, r.Name, r.Icon, r.Color, r.AllowedParentTypeIds ?? [], r.DescriptionTemplate,
            r.HiddenSystemFields ?? [], r.IsEnabled)), ct)).ToActionResult(errorMapper);

    [HttpPut("types/order")]
    [ProducesEnvelope<IReadOnlyList<ItemTypeDto>>]
    public async Task<IActionResult> ReorderTypesAsync(string key, OrderRequest r, CancellationToken ct)
        => (await sender.Send(new ReorderTypesCommand(new ReorderTypesInput(UserId, key, r.Ids)), ct)).ToActionResult(errorMapper);

    /// <summary>Removes a type no item uses; 409 while items of it exist.</summary>
    [HttpDelete("types/{typeId:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteTypeAsync(string key, Guid typeId, CancellationToken ct)
        => (await sender.Send(new DeleteTypeCommand(new DeleteTypeInput(UserId, key, typeId)), ct)).ToActionResult(errorMapper);

    [HttpPost("types/{typeId:guid}/states")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> AddStateAsync(string key, Guid typeId, StateRequest r, CancellationToken ct)
        => (await sender.Send(new AddStateCommand(new AddStateInput(UserId, key, typeId, r.Name, r.Color, r.Category)), ct))
            .ToActionResult(errorMapper);

    [HttpPut("types/{typeId:guid}/states/{stateId:guid}")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> UpdateStateAsync(string key, Guid typeId, Guid stateId, StateRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateStateCommand(new UpdateStateInput(UserId, key, typeId, stateId, r.Name, r.Color, r.Category)), ct))
            .ToActionResult(errorMapper);

    [HttpPut("types/{typeId:guid}/states/order")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> ReorderStatesAsync(string key, Guid typeId, OrderRequest r, CancellationToken ct)
        => (await sender.Send(new ReorderStatesCommand(new ReorderStatesInput(UserId, key, typeId, r.Ids)), ct)).ToActionResult(errorMapper);

    /// <summary>Removes a state; <paramref name="moveTo"/> is where its items go, required when it has any.</summary>
    [HttpDelete("types/{typeId:guid}/states/{stateId:guid}")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> DeleteStateAsync(
        string key, Guid typeId, Guid stateId, [FromQuery] Guid? moveTo = null, CancellationToken ct = default)
        => (await sender.Send(new DeleteStateCommand(new DeleteStateInput(UserId, key, typeId, stateId, moveTo)), ct)).ToActionResult(errorMapper);

    /// <summary>Replaces the type's transitions; an empty list lets any state go to any state.</summary>
    [HttpPut("types/{typeId:guid}/transitions")]
    [ProducesEnvelope<ItemTypeDto>]
    public async Task<IActionResult> SetTransitionsAsync(
        string key, Guid typeId, IReadOnlyList<TransitionRequest> r, CancellationToken ct)
        => (await sender.Send(new SetTransitionsCommand(new SetTransitionsInput(
            UserId, key, typeId, [.. r.Select(t => new TransitionSpec(t.FromStateId, t.ToStateId, t.Reasons ?? []))])), ct))
            .ToActionResult(errorMapper);
}
