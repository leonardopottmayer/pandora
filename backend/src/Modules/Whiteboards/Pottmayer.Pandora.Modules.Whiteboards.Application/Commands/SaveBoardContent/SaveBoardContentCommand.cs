using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardContent;

public sealed record SaveBoardContentInput(Guid UserId, Guid BoardId, string Document, int Version);

/// <summary>Replaces a board's document (the web's autosave), when <c>Version</c> is still the stored one.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class SaveBoardContentCommand(SaveBoardContentInput input) : CommandBase<SaveBoardContentInput, BoardVersionDto>(input);
