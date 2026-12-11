using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardContent;

/// <param name="Version">The version the document was loaded at, or the one the last save answered.</param>
public sealed record SaveBoardContentInput(Guid UserId, Guid BoardId, string Document, int Version);

/// <summary>
/// Replaces a board's document (the web's autosave) when <c>Version</c> is still the stored one; refused as a conflict
/// when another save got there first. Every ten minutes of editing, the replaced document is kept in the history.
/// </summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SaveBoardContentCommand(SaveBoardContentInput input) : CommandBase<SaveBoardContentInput, BoardVersionDto>(input);
