using System.Net.Mime;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFolder;
using Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeTag;
using Pottmayer.Pandora.Modules.Files.Application.Commands.DeleteLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Commands.UploadByLink;
using Pottmayer.Pandora.Modules.Files.Application.Commands.UploadLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFileContent;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryTree;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetTags;
using Pottmayer.Pandora.Modules.Files.Application.Queries.ListLibraryFiles;
using Pottmayer.Pandora.Modules.Files.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Files.Presentation.Controllers;

/// <summary>The library: files Pandora keeps, in folders, with tags. Other modules reference them by id.</summary>
[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/files/library")]
public sealed class LibraryController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    // ── Folders ──

    [HttpGet("folders")]
    [ProducesEnvelope<LibraryTreeDto>]
    public async Task<IActionResult> GetFoldersAsync(CancellationToken ct) =>
        (await sender.Send(new GetLibraryTreeQuery(new GetLibraryTreeInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost("folders")]
    [ProducesEnvelope<LibraryFolderDto>]
    public Task<IActionResult> CreateFolderAsync(CreateLibraryFolderRequest body, CancellationToken ct) =>
        ChangeFolderAsync(null, new LibraryFolderChange.Create(body.Name, body.ParentId), ct);

    [HttpPut("folders/{id:guid}")]
    [ProducesEnvelope<LibraryFolderDto>]
    public Task<IActionResult> UpdateFolderAsync(Guid id, ChangeLibraryFolderRequest body, CancellationToken ct) =>
        ChangeFolderAsync(id, body.Name is not null
            ? new LibraryFolderChange.Rename(body.Name)
            : new LibraryFolderChange.Move(body.ParentId), ct);

    /// <summary>Moves what the folder holds up a level, then removes it.</summary>
    [HttpDelete("folders/{id:guid}")]
    [ProducesEnvelope<LibraryFolderDto>]
    public Task<IActionResult> DeleteFolderAsync(Guid id, CancellationToken ct) =>
        ChangeFolderAsync(id, new LibraryFolderChange.Delete(), ct);

    // ── Tags ──

    [HttpGet("tags")]
    [ProducesEnvelope<IReadOnlyList<TagDto>>]
    public async Task<IActionResult> GetTagsAsync(CancellationToken ct) =>
        (await sender.Send(new GetTagsQuery(new GetTagsInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost("tags")]
    [ProducesEnvelope<TagDto>]
    public async Task<IActionResult> CreateTagAsync(SaveTagRequest body, CancellationToken ct) =>
        (await sender.Send(new ChangeTagCommand(new ChangeTagInput(UserId, null, body.Name, body.Color)), ct)).ToActionResult(errorMapper);

    [HttpPut("tags/{id:guid}")]
    [ProducesEnvelope<TagDto>]
    public async Task<IActionResult> UpdateTagAsync(Guid id, SaveTagRequest body, CancellationToken ct) =>
        (await sender.Send(new ChangeTagCommand(new ChangeTagInput(UserId, id, body.Name, body.Color)), ct)).ToActionResult(errorMapper);

    [HttpDelete("tags/{id:guid}")]
    [ProducesEnvelope<TagDto>]
    public async Task<IActionResult> DeleteTagAsync(Guid id, CancellationToken ct) =>
        (await sender.Send(new ChangeTagCommand(new ChangeTagInput(UserId, id, null, null, Delete: true)), ct)).ToActionResult(errorMapper);

    // ── Files ──

    /// <summary>
    /// A folder's own files with <c>folderId</c>, the root's with <c>root</c>, else every folder; narrowed by
    /// <c>q</c> (name), <c>category</c>, <c>tagIds</c> (all of them) and <c>unused</c>. Newest first.
    /// </summary>
    [HttpGet]
    [ProducesEnvelope<PageDto<LibraryFileDto>>]
    public async Task<IActionResult> ListAsync(
        [FromQuery] Guid? folderId,
        [FromQuery] bool root = false,
        [FromQuery] string? q = null,
        [FromQuery] string? category = null,
        [FromQuery] Guid[]? tagIds = null,
        [FromQuery] bool unused = false,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default) =>
        (await sender.Send(new ListLibraryFilesQuery(new ListLibraryFilesInput(
            UserId, folderId, root, q, category, tagIds, unused, skip, take)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [Consumes("multipart/form-data")]
    [ProducesEnvelope<LibraryFileDto>]
    public async Task<IActionResult> UploadAsync(IFormFile file, [FromForm] Guid? folderId, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);

        return (await sender.Send(new UploadLibraryFileCommand(new UploadLibraryFileInput(
            UserId, folderId, file.FileName, file.ContentType, ms.ToArray())), ct)).ToActionResult(errorMapper);
    }

    /// <summary>
    /// Adds a file through a one-time upload link (<c>files_create_upload_link</c>): no sign-in, the token is
    /// the authorization and is spent by the call.
    /// </summary>
    [AllowAnonymous]
    [HttpPost("uploads/{token}")]
    [Consumes("multipart/form-data")]
    [ProducesEnvelope<LibraryFileDto>]
    public async Task<IActionResult> UploadByLinkAsync(string token, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        using var ms = new MemoryStream();
        await stream.CopyToAsync(ms, ct);

        return (await sender.Send(new UploadByLinkCommand(new UploadByLinkInput(
            token, file.FileName, file.ContentType, ms.ToArray())), ct)).ToActionResult(errorMapper);
    }

    /// <summary>The file with its tags, its original name and where it is used.</summary>
    [HttpGet("{id:guid}")]
    [ProducesEnvelope<LibraryFileDetailDto>]
    public async Task<IActionResult> GetAsync(Guid id, CancellationToken ct) =>
        (await sender.Send(new GetLibraryFileQuery(new GetLibraryFileInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<LibraryFileDto>]
    public async Task<IActionResult> UpdateAsync(Guid id, ChangeLibraryFileRequest body, CancellationToken ct) =>
        (await sender.Send(new ChangeLibraryFileCommand(new ChangeLibraryFileInput(
            UserId, id, body.Name, body.FolderId, body.ToRoot, body.TagIds)), ct)).ToActionResult(errorMapper);

    /// <summary>Deletes for good; 409 <c>Files.LibraryFileInUse</c> while a module uses it.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct) =>
        (await sender.Send(new DeleteLibraryFileCommand(new DeleteLibraryFileInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>The bytes, inline; <c>download=true</c> asks the browser to save them.</summary>
    [HttpGet("{id:guid}/content")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public Task<IActionResult> ContentAsync(Guid id, [FromQuery] bool download = false, CancellationToken ct = default) =>
        ServeAsync(id, thumbnail: false, download, ct);

    /// <summary>An image, at most 400 px on its longer side; 404 for a file that is not an image.</summary>
    [HttpGet("{id:guid}/thumbnail")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "application/octet-stream")]
    public Task<IActionResult> ThumbnailAsync(Guid id, CancellationToken ct) => ServeAsync(id, thumbnail: true, download: false, ct);

    private async Task<IActionResult> ChangeFolderAsync(Guid? id, LibraryFolderChange change, CancellationToken ct) =>
        (await sender.Send(new ChangeLibraryFolderCommand(new ChangeLibraryFolderInput(UserId, id, change)), ct)).ToActionResult(errorMapper);

    private async Task<IActionResult> ServeAsync(Guid id, bool thumbnail, bool download, CancellationToken ct)
    {
        var result = await sender.Send(new GetLibraryFileContentQuery(new GetLibraryFileContentInput(UserId, id, thumbnail)), ct);
        if (result.IsFailure)
        {
            var error = result.Errors[0];
            return StatusCode(errorMapper.MapToStatusCode(error.Type), errorMapper.Map(error));
        }

        var content = result.Value!;
        Response.Headers.ContentDisposition = new ContentDisposition { Inline = !download, FileName = content.FileName }.ToString();
        // A rename changes the download name, so the original is not immutable; the thumbnail is.
        Response.Headers.CacheControl = thumbnail ? "private, max-age=31536000, immutable" : "private, no-cache";
        return File(content.Content, content.ContentType);
    }
}
