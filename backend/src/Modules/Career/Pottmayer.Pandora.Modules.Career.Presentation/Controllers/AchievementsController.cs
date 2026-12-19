using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Commands.WriteAchievement;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetAchievements;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: achievements, written by the user or proposed by "Write with AI".</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/achievements")]
public sealed class AchievementsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<AchievementDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct)
        => (await sender.Send(new GetAchievementsQuery(new GetAchievementsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<AchievementDto>]
    public async Task<IActionResult> CreateAsync(AchievementRequest r, CancellationToken ct)
        => (await sender.Send(new CreateAchievementCommand(new CreateAchievementInput(UserId, r.PositionId, r.ProjectId, r.Title, r.Format,
            r.Situation, r.Task, r.Action, r.Result, r.Metric, r.Text, r.Language, r.TechnologyIds, r.LogEntryIds)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<AchievementDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, AchievementRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateAchievementCommand(new UpdateAchievementInput(UserId, id, r.PositionId, r.ProjectId, r.Title, r.Format,
            r.Situation, r.Task, r.Action, r.Result, r.Metric, r.Text, r.Language, r.TechnologyIds, r.LogEntryIds)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteAchievementCommand(new DeleteAchievementInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>"Write with AI": a proposal from log entries, a project and notes; nothing is saved.</summary>
    [HttpPost("write")]
    [ProducesEnvelope<AchievementProposalDto>]
    public async Task<IActionResult> WriteAsync(WriteAchievementRequest r, CancellationToken ct)
        => (await sender.Send(new WriteAchievementCommand(new WriteAchievementInput(UserId, r.Format, r.Language, r.LogEntryIds, r.ProjectId,
            r.PositionId, r.Notes)), ct)).ToActionResult(errorMapper);
}
