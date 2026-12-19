using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateCredential;
using Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteCredential;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetCredentials;
using Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateCredential;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: education, certifications, courses, languages and awards.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/credentials")]
public sealed class CredentialsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<CredentialDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct = default)
        => (await sender.Send(new GetCredentialsQuery(new GetCredentialsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<CredentialDto>]
    public async Task<IActionResult> CreateAsync(CredentialRequest r, CancellationToken ct)
        => (await sender.Send(new CreateCredentialCommand(new CreateCredentialInput(UserId, r.Kind, r.Title, r.Institution, r.Level, r.StartDate, r.EndDate, r.Url, r.Details)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<CredentialDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, CredentialRequest r, CancellationToken ct)
        => (await sender.Send(new UpdateCredentialCommand(new UpdateCredentialInput(UserId, id, r.Kind, r.Title, r.Institution, r.Level, r.StartDate, r.EndDate, r.Url, r.Details)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteCredentialCommand(new DeleteCredentialInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
