using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardContent;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardArchived;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoard;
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
        => (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpGet("{id:guid}")]
    [ProducesEnvelope<BoardDto>]
    public async Task<IActionResult> GetOneAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new GetBoardQuery(new GetBoardInput(UserId, id)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> RenameAsync(Guid id, RenameBoardRequest r, CancellationToken ct)
        => (await sender.Send(new RenameBoardCommand(new RenameBoardInput(UserId, id, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/archive")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> ArchiveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, true)), ct)).ToActionResult(errorMapper);

    [HttpPost("{id:guid}/unarchive")]
    [ProducesEnvelope<BoardSummaryDto>]
    public async Task<IActionResult> UnarchiveAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, false)), ct)).ToActionResult(errorMapper);

    /// <summary>The web's autosave: the whole document, refused with 409 when another save got there first.</summary>
    [HttpPut("{id:guid}/content")]
    [RequestSizeLimit(16 * 1024 * 1024)]
    [ProducesEnvelope<BoardVersionDto>]
    public async Task<IActionResult> SaveContentAsync(Guid id, SaveBoardContentRequest r, CancellationToken ct)
        => (await sender.Send(new SaveBoardContentCommand(new SaveBoardContentInput(UserId, id, r.Document.GetRawText(), r.Version)), ct))
            .ToActionResult(errorMapper);

    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteBoardCommand(new DeleteBoardInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
