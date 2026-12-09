using System.Net.Mime;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.UploadImage;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetImage;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>
/// The images boards show (spec Q5): upload one, then put its id in an image item. An agent with an API key uploads
/// with <c>curl -F file=@picture.png</c>.
/// </summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/images")]
public sealed class BoardImagesController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(21 * 1024 * 1024)]
    [ProducesEnvelope<BoardImageDto>]
    public async Task<IActionResult> UploadAsync(IFormFile file, [FromForm] Guid? boardId, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);

        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        var result = await sender.Send(new UploadBoardImageCommand(new UploadBoardImageInput(
            UserId, boardId, file.FileName, contentType, ms.ToArray())), ct);
        return result.ToActionResult(errorMapper);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public Task<IActionResult> ContentAsync(Guid id, CancellationToken ct) => ServeAsync(id, preview: false, ct);

    /// <summary>At most 1024 px on its longer side (WebP); the original when that is already smaller.</summary>
    [HttpGet("{id:guid}/preview")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public Task<IActionResult> PreviewAsync(Guid id, CancellationToken ct) => ServeAsync(id, preview: true, ct);

    private async Task<IActionResult> ServeAsync(Guid id, bool preview, CancellationToken ct)
    {
        var result = await sender.Send(new GetBoardImageQuery(new GetBoardImageInput(UserId, id, preview)), ct);
        if (result.IsFailure)
        {
            var error = result.Errors[0];
            return StatusCode(errorMapper.MapToStatusCode(error.Type), errorMapper.Map(error));
        }

        var content = result.Value!;
        // An id addresses bytes that never change, so the browser may keep them for good.
        Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = content.FileName }.ToString();
        Response.Headers.CacheControl = "private, max-age=31536000, immutable";
        Response.Headers.XContentTypeOptions = "nosniff";
        return File(content.Content, content.ContentType);
    }
}
