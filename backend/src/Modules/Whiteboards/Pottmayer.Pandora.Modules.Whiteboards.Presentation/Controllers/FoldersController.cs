using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.MoveFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameFolder;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetFolders;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.Requests;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;
using Pottmayer.Tars.Web.Http.Abstractions;
using Pottmayer.Tars.Web.Http.AspNetCore.Attributes;
using Pottmayer.Tars.Web.Http.AspNetCore.Extensions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Controllers;

/// <summary>The folders the user keeps boards in.</summary>
[ApiController]
[Authorize]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/whiteboards/folders")]
public sealed class FoldersController(
    ISender sender,
    IHttpErrorMapper errorMapper,
    IUserContextAccessor<UserData> userContextAccessor) : ControllerBase
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [HttpGet]
    [ProducesEnvelope<IReadOnlyList<FolderDto>>]
    public async Task<IActionResult> GetAsync(CancellationToken ct)
        => (await sender.Send(new GetFoldersQuery(new GetFoldersInput(UserId)), ct)).ToActionResult(errorMapper);

    [HttpPost]
    [ProducesEnvelope<FolderDto>]
    public async Task<IActionResult> CreateAsync(CreateFolderRequest r, CancellationToken ct)
        => (await sender.Send(new CreateFolderCommand(new CreateFolderInput(UserId, r.Name, r.ParentId)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}")]
    [ProducesEnvelope<FolderDto>]
    public async Task<IActionResult> RenameAsync(Guid id, RenameBoardRequest r, CancellationToken ct)
        => (await sender.Send(new RenameFolderCommand(new RenameFolderInput(UserId, id, r.Name)), ct)).ToActionResult(errorMapper);

    [HttpPut("{id:guid}/parent")]
    [ProducesEnvelope<FolderDto>]
    public async Task<IActionResult> MoveAsync(Guid id, MoveFolderRequest r, CancellationToken ct)
        => (await sender.Send(new MoveFolderCommand(new MoveFolderInput(UserId, id, r.ParentId)), ct)).ToActionResult(errorMapper);

    /// <summary>Deletes the folder; what it holds moves to its parent.</summary>
    [HttpDelete("{id:guid}")]
    [ProducesEnvelope<bool>]
    public async Task<IActionResult> DeleteAsync(Guid id, CancellationToken ct)
        => (await sender.Send(new DeleteFolderCommand(new DeleteFolderInput(UserId, id)), ct)).ToActionResult(errorMapper);
}
