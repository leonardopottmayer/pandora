using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Tars.Web.Http.RateLimiting.AspNetCore;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.BeginRegistration;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.FinishRegistration;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.Remove;
using Pottmayer.Pandora.Modules.Identity.Application.Commands.Passkeys.Rename;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Application.Queries.Passkeys.GetPasskeys;
using Pottmayer.Pandora.Modules.Identity.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Identity.Presentation.Controllers;

/// <summary>The signed-in user's passkeys. Session only: an API key can't add a way in.</summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/identity/passkeys")]
[Authorize(AuthenticationSchemes = SessionAuthorization.Scheme)]
public sealed class PasskeysController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<PasskeyDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct)
    {
        var result = await sender.Send(new GetPasskeysQuery(new GetPasskeysInput(UserId)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("registration/options")]
    [TarsRateLimit(RateLimitPolicies.Auth)]
    [ProducesEnvelope<PasskeyCeremonyDto>]
    public async Task<IActionResult> RegistrationOptionsAsync(PasskeyPasswordRequest request, CancellationToken ct)
    {
        var command = new BeginPasskeyRegistrationCommand(new BeginPasskeyRegistrationInput(UserId, request.Password));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost("registration")]
    [ProducesEnvelope<PasskeyDto>]
    public async Task<IActionResult> RegisterAsync(FinishPasskeyRegistrationRequest request, CancellationToken ct)
    {
        var command = new FinishPasskeyRegistrationCommand(new FinishPasskeyRegistrationInput(
            UserId, request.CeremonyId, request.Response.GetRawText(), request.Name));
        var result = await sender.Send(command, ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPatch("{id:guid}")]
    [ProducesEnvelope<PasskeyDto>]
    public async Task<IActionResult> RenameAsync(Guid id, RenamePasskeyRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new RenamePasskeyCommand(new RenamePasskeyInput(UserId, id, request.Name)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpDelete("{id:guid}")]
    [TarsRateLimit(RateLimitPolicies.Auth)]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> RemoveAsync(Guid id, PasskeyPasswordRequest request, CancellationToken ct)
    {
        var result = await sender.Send(new RemovePasskeyCommand(new RemovePasskeyInput(UserId, id, request.Password)), ct);
        return result.ToActionResult(errorMapper);
    }
}
