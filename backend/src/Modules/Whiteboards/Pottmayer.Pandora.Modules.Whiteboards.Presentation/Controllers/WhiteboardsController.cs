using Asp.Versioning;
using System.Net.Mime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RestoreBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveAsTemplate;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardContent;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardPicture;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardArchived;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardPicture;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>The user's whiteboards and their documents.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/boards")]
public sealed class WhiteboardsController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<BoardSummaryDto>>]
    public async Task<IActionResult> GetAsync([FromQuery] bool archived = false, CancellationToken ct = default)
        => (await sender.Send(new GetBoardsQuery(new GetBoardsInput(UserId, archived)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> CreateAsync(CreateBoardRequest r, CancellationToken ct)
        => (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, r.Name, r.TemplateId, r.PackTemplate, r.FolderId)), ct)).ToActionResult(errorMapper);

    [HttpGet("{id:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> GetOneAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new GetBoardQuery(new GetBoardInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> RenameAsync(Guid id, RenameBoardRequest r, CancellationToken ct)
        => (await sender.Send(new RenameBoardCommand(new RenameBoardInput(UserId, id, r.Name)), ct)).ToActionResult(errorMapper);

    /// <summary>Moves the board into a folder, or to the root.</summary>
    [HttpPut("{id:guid}/folder")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> MoveAsync(Guid id, MoveToFolderRequest r, CancellationToken ct)
        => (await sender.Send(new MoveBoardCommand(new MoveBoardInput(UserId, id, r.FolderId)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/archive")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, true)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/unarchive")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> UnarchiveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, false)), ct)).ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteBoardCommand(new DeleteBoardInput(UserId, id)), ct)).ToActionResult(errorMapper);

    /// <summary>The web's autosave: the whole document, refused with 409 when another save got there first.</summary>
    [HttpPut("{id:guid}/content")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [ProducesEnvelope<BoardVersionDto>]
    public async Task<IActionResult> SaveContentAsync(Guid id, SaveBoardContentRequest r, CancellationToken ct)
        => (await sender.Send(new SaveBoardContentCommand(new SaveBoardContentInput(UserId, id, r.Document.GetRawText(), r.Version)), ct))
            .ToActionResult(errorMapper);

    /// <summary>The board's history, newest first, 100 at a time below <paramref name="before"/>.</summary>
    [HttpGet("{id:guid}/versions")]
    [ProducesEnvelope<IReadOnlyList<BoardHistoryEntryDto>>]
    public async Task<IActionResult> ListVersionsAsync(Guid id, [FromQuery] long? before, CancellationToken ct)
        => (await sender.Send(new GetBoardVersionsQuery(new GetBoardVersionsInput(UserId, id, before)), ct)).ToActionResult(errorMapper);

    [HttpGet("{id:guid}/versions/{number:long}")]
    [ProducesEnvelope<BoardHistoryVersionDto>]
    public async Task<IActionResult> GetVersionAsync(Guid id, long number, CancellationToken ct)
        => (await sender.Send(new GetBoardVersionQuery(new GetBoardVersionInput(UserId, id, number)), ct)).ToActionResult(errorMapper);

    /// <summary>"Save version": keeps the current document with a name.</summary>
    [HttpPost("{id:guid}/versions")]
    [ProducesEnvelope<BoardHistoryEntryDto>]
    public async Task<IActionResult> SaveVersionAsync(Guid id, BoardVersionNameRequest r, CancellationToken ct)
        => (await sender.Send(new SaveBoardVersionCommand(new SaveBoardVersionInput(UserId, id, r.Name ?? "")), ct)).ToActionResult(errorMapper);

    /// <summary>Names a version; an empty name clears it.</summary>
    [HttpPatch("{id:guid}/versions/{number:long}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> RenameVersionAsync(Guid id, long number, BoardVersionNameRequest r, CancellationToken ct)
        => (await sender.Send(new RenameBoardVersionCommand(new RenameBoardVersionInput(UserId, id, number, r.Name)), ct)).ToActionResult(errorMapper);

    /// <summary>Makes a version the board's document; 409 when the board changed after <c>expectedVersion</c>.</summary>
    [HttpPost("{id:guid}/versions/{number:long}/restore")]
    [ProducesEnvelope<BoardVersionDto>]
    public async Task<IActionResult> RestoreVersionAsync(Guid id, long number, RestoreBoardVersionRequest r, CancellationToken ct)
        => (await sender.Send(new RestoreBoardVersionCommand(new RestoreBoardVersionInput(UserId, id, number, r.ExpectedVersion)), ct))
            .ToActionResult(errorMapper);

    /// <summary>
    /// The picture the web took: a PNG of at most 2048 px a side and 5 MB, the document version it shows and the board
    /// area it covers.
    /// </summary>
    [HttpPut("{id:guid}/picture")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> SetPictureAsync(
        Guid id, IFormFile file, [FromForm] int version, [FromForm] double x, [FromForm] double y, [FromForm] double w,
        [FromForm] double h, CancellationToken ct)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, ct);
        return (await sender.Send(new SetBoardPictureCommand(new SetBoardPictureInput(UserId, id, content.ToArray(), version, x, y, w, h)), ct))
            .ToActionResult(errorMapper);
    }

    /// <summary>The board's last picture (its thumbnail in the list), as a PNG.</summary>
    [HttpGet("{id:guid}/picture")]
    [ProducesResponseType<Stream>(StatusCodes.Status200OK, "image/png")]
    public async Task<IActionResult> GetPictureAsync(Guid id, CancellationToken ct)
    {
        var result = await sender.Send(new GetBoardPictureQuery(new GetBoardPictureInput(UserId, id)), ct);
        if (result.IsFailure) return result.ToActionResult(errorMapper);

        // A new picture replaces it under the same address: the browser asks again each time.
        Response.Headers.CacheControl = "private, no-cache";
        Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = "picture.png" }.ToString();
        return File(result.Value!.Content, "image/png");
    }

    /// <summary>Copies the board into a new template of the user.</summary>
    [HttpPost("{id:guid}/save-as-template")]
    [ProducesEnvelope<UserTemplateDto>]
    public async Task<IActionResult> SaveAsTemplateAsync(Guid id, SaveAsTemplateRequest r, CancellationToken ct)
        => (await sender.Send(new SaveAsTemplateCommand(new SaveAsTemplateInput(UserId, id, r.Name)), ct)).ToActionResult(errorMapper);
}
