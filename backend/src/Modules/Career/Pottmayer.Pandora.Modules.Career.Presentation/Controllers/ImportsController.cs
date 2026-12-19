using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateImport;
using Pottmayer.Pandora.Modules.Career.Application.Queries.GetImports;
using Pottmayer.Pandora.Modules.Career.Domain.Values;

namespace Pottmayer.Pandora.Modules.Career.Presentation.Controllers;

/// <summary>Career: resumes and profile texts read by AI into drafts (spec §7.2). Reading happens later, in a job.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/career/imports")]
public sealed class ImportsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<ImportDto>>]
    public async Task<IActionResult> ListAsync(CancellationToken ct = default)
        => (await sender.Send(new GetImportsQuery(new GetImportsInput(UserId)), ct)).ToActionResult(errorMapper);

    /// <summary>Queues a pasted text (a LinkedIn profile, a resume in text).</summary>
    [HttpPost("text")]
    [ProducesEnvelope<ImportDto>]
    public async Task<IActionResult> CreateFromTextAsync(ImportTextRequest r, CancellationToken ct)
        => (await sender.Send(new CreateImportCommand(new CreateImportInput(UserId, ImportOrigins.App, r.Text ?? "", null, null)), ct)).ToActionResult(errorMapper);

    /// <summary>Stores a PDF or an image in the library's Career folder and queues it.</summary>
    [HttpPost("file")]
    [Consumes("multipart/form-data")]
    [ProducesEnvelope<ImportDto>]
    public async Task<IActionResult> CreateFromFileAsync(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);
        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        return (await sender.Send(new CreateImportCommand(new CreateImportInput(
            UserId, ImportOrigins.App, null, null, new ImportUpload(file.FileName, contentType, ms.ToArray()))), ct)).ToActionResult(errorMapper);
    }

    /// <summary>Queues a PDF or an image already in the library.</summary>
    [HttpPost("library-file")]
    [ProducesEnvelope<ImportDto>]
    public async Task<IActionResult> CreateFromLibraryFileAsync(ImportLibraryFileRequest r, CancellationToken ct)
        => (await sender.Send(new CreateImportCommand(new CreateImportInput(UserId, ImportOrigins.App, null, r.LibraryFileId, null)), ct)).ToActionResult(errorMapper);
}
