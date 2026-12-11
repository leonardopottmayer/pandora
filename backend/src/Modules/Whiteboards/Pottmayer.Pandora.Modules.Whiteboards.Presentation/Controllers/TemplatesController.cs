using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteTemplate;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameTemplate;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackTemplates;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetTemplates;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>
/// The templates the user saved from their boards (POST boards/{id}/save-as-template makes one), and those that come
/// in packs.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/templates")]
public sealed class TemplatesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<UserTemplateDto>>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => (await sender.Send(new GetTemplatesQuery(new GetTemplatesInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpGet("packs")]
    [ProducesEnvelope<IReadOnlyList<PackTemplateDto>>]
    public async Task<IActionResult> GetFromPacksAsync(CancellationToken ct)
        => (await sender.Send(new GetPackTemplatesQuery(new GetPackTemplatesInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<UserTemplateDto>]
    public async Task<IActionResult> RenameAsync(Guid id, RenameTemplateRequest r, CancellationToken ct)
        => (await sender.Send(new RenameTemplateCommand(new RenameTemplateInput(UserId, id, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteTemplateCommand(new DeleteTemplateInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
