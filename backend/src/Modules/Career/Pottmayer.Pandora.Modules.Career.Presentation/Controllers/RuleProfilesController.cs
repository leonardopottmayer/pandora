using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateRuleProfile;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteRuleProfile;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateRuleProfile;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetRuleProfiles;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: named writing rules documents follow.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/rule-profiles")]
public sealed class RuleProfilesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<RuleProfileDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct = default)
        => (await sender.Send(new GetRuleProfilesQuery(new GetRuleProfilesInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<RuleProfileDto>]
    public async Task<IActionResult> CreateAsync(RuleProfileRequest r, CancellationToken ct)
        => (await sender.Send(new CreateRuleProfileCommand(new CreateRuleProfileInput(UserId, r.Name, r.Language, r.MaxPages,
            r.MinAchievementsPerPosition, r.MaxAchievementsPerPosition, r.AchievementFormat, r.RequireMetric, r.HighlightTechnologyIds, r.Instructions)), ct))
            .ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<RuleProfileDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, RuleProfileRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateRuleProfileCommand(new UpdateRuleProfileInput(UserId, id, r.Name, r.Language, r.MaxPages,
            r.MinAchievementsPerPosition, r.MaxAchievementsPerPosition, r.AchievementFormat, r.RequireMetric, r.HighlightTechnologyIds, r.Instructions)), ct))
            .ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteRuleProfileCommand(new DeleteRuleProfileInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
