using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetTopics;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Controllers;

/// <summary>The searches (topics) in the user's radars.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/radar")]
public sealed class TopicsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet("topics")]
    [ProducesEnvelope<IReadOnlyList<TopicDto>>]
    public async Task<IActionResult> GetAsync([FromQuery] Guid? radarId, CancellationToken ct)
        => (await sender.Send(new GetTopicsQuery(new GetTopicsInput(UserId, radarId)), ct)).ToActionResult(errorMapper);

    [HttpPost("topics")]
    [ProducesEnvelope<TopicDto>]
    public async Task<IActionResult> CreateAsync(TopicSettingsInput r, CancellationToken ct)
        => (await sender.Send(new CreateTopicCommand(new CreateTopicInput(UserId, r)), ct)).ToActionResult(errorMapper);

    [HttpPut("topics/{id:guid}")]
    [ProducesEnvelope<TopicDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, TopicSettingsInput r, CancellationToken ct)
        => (await sender.Send(new UpdateTopicCommand(new UpdateTopicInput(UserId, id, r)), ct)).ToActionResult(errorMapper);

    [HttpDelete("topics/{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteTopicCommand(new DeleteTopicInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
