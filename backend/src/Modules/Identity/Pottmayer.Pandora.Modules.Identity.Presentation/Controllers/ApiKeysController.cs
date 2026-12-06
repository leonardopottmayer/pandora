using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.CreateApiKey;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.RevokeApiKey;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.RotateApiKey;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.UpdateApiKey;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Application.Queries.ApiKeys.GetApiKeyRequests;
using Pottmayer.Pandora.Modules.Identity.Application.Queries.ApiKeys.GetApiKeys;
using Pottmayer.Pandora.Modules.Identity.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Identity.Presentation.Controllers;

/// <summary>
/// The user's own API keys. Session only: a key never manages keys, so a leaked one cannot mint more.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize(AuthenticationSchemes = SessionAuthorization.Scheme)]
[Route("api/v{version:apiVersion}/identity/api-keys")]
public sealed class ApiKeysController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<ApiKeyDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct) =>
        (await sender.Send(new GetApiKeysQuery(new GetApiKeysInput(UserId)), ct)).ToActionResult(errorMapper);

    /// <summary>Creates a key. The response carries its secret — the only time it is ever returned.</summary>
    [HttpPost]
    [ProducesEnvelope<ApiKeySecretDto>]
    public async Task<IActionResult> CreateAsync(CreateApiKeyRequest body, CancellationToken ct) =>
        (await sender.Send(new CreateApiKeyCommand(new CreateApiKeyInput(
            UserId, body.Name, body.Kind, body.Access, body.Permissions, body.ExpiresAt)), ct)).ToActionResult(errorMapper);

    [HttpPatch("{id:guid}")]
    [ProducesEnvelope<ApiKeyDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, UpdateApiKeyRequest body, CancellationToken ct) =>
        (await sender.Send(new UpdateApiKeyCommand(new UpdateApiKeyInput(
            UserId, id, body.Name, body.Access, body.Permissions, body.ExpiresAt)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/rotate")]
    [ProducesEnvelope<ApiKeySecretDto>]
    public async Task<IActionResult> RotateAsync(Guid id, CancellationToken ct) =>
        (await sender.Send(new RotateApiKeyCommand(new RotateApiKeyInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> RevokeAsync(Guid id, CancellationToken ct) =>
        (await sender.Send(new RevokeApiKeyCommand(new RevokeApiKeyInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpGet("{id:guid}/requests")]
    [ProducesEnvelope<IReadOnlyList<ApiKeyRequestDto>>]
    public async Task<IActionResult> RequestsAsync(
        Guid id, [FromQuery] string? status, [FromQuery] DateTimeOffset? before, [FromQuery] int? limit, CancellationToken ct) =>
        (await sender.Send(new GetApiKeyRequestsQuery(new GetApiKeyRequestsInput(UserId, id, status, before, limit)), ct))
            .ToActionResult(errorMapper);
}
