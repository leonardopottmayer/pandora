using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.ImportDiagram;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>Mermaid code or a draw.io file turned into board items; the editor places them and saves the board.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/import")]
public sealed class ImportController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpPost]
    [ProducesEnvelope<ImportedDiagramDto>]
    public async Task<IActionResult> ImportAsync(ImportDiagramRequest r, CancellationToken ct)
        => (await sender.Send(new ImportDiagramQuery(new ImportDiagramInput(UserId, r.Format == "drawio" ? DiagramFormat.Drawio : DiagramFormat.Mermaid, r.Source)), ct)).ToActionResult(errorMapper);
}
