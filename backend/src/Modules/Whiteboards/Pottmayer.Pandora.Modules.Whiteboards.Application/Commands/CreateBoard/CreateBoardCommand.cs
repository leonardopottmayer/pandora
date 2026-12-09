using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

/// <param name="TemplateId">A built-in template's name (as <c>kanban</c>) or the id of one of the user's templates.</param>
public sealed record CreateBoardInput(Guid UserId, string Name, string? TemplateId = null);

/// <summary>Creates a board, empty or with a copy of a template's document.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Create)]
public sealed class CreateBoardCommand(CreateBoardInput input) : CommandBase<CreateBoardInput, BoardDto>(input);
