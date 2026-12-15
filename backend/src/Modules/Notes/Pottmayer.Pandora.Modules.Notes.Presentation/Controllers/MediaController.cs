using System.Net.Mime;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.UploadMedia;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetMediaContent;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.LookupMedia;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Controllers;

/// <summary>
/// The images and files notes embed. They are library files (Files): this is where a note uploads one,
/// into the library's Notes folder, and where the URLs written in pages get their bytes. Organizing
/// them (folders, rename, delete) happens in the library.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/notes/media")]
public sealed class MediaController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    /// <summary>The files behind these ids — for a page drawing what it embeds.</summary>
    [HttpGet("lookup")]
    [ProducesEnvelope<IReadOnlyList<MediaItemDto>>]
    public async Task<IActionResult> LookupAsync([FromQuery] Guid[] ids, CancellationToken ct)
    {
        var result = await sender.Send(new LookupMediaQuery(new LookupMediaInput(UserId, ids)), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesEnvelope<MediaItemDto>]
    public async Task<IActionResult> UploadAsync(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);

        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        var result = await sender.Send(new UploadMediaCommand(new UploadMediaInput(UserId, file.FileName, contentType, ms.ToArray())), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public Task<IActionResult> ContentAsync(Guid id, CancellationToken ct) => ServeAsync(id, thumbnail: false, ct);

    [HttpGet("{id:guid}/thumbnail")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public Task<IActionResult> ThumbnailAsync(Guid id, CancellationToken ct) => ServeAsync(id, thumbnail: true, ct);

    private async Task<IActionResult> ServeAsync(Guid id, bool thumbnail, CancellationToken ct)
    {
        var result = await sender.Send(new GetMediaContentQuery(new GetMediaContentInput(UserId, id, thumbnail)), ct);
        if (result.IsFailure)
        {
            var error = result.Errors[0];
            return StatusCode(errorMapper.MapToStatusCode(error.Type), errorMapper.Map(error));
        }

        var content = result.Value!;

        // Inline (not "attachment") so an embedded image renders in place; the file name still rides
        // along for files the user saves. An id addresses bytes that never change, so the browser may
        // keep them for good.
        Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = content.FileName }.ToString();
        Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        return File(content.Content, content.ContentType);
    }
}
