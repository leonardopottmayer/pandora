using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;

/// <param name="TemplateId">One of the user's templates to copy; an empty board when left out.</param>
/// <param name="PackTemplate">Instead, a template from a pack the user may use: <c>pack.key</c>, as <c>er.database-model</c>.</param>
/// <param name="FolderId">The folder it goes in; the root when left out.</param>
public sealed record CreateBoardInput(Guid UserId, string Name, Guid? TemplateId = null, string? PackTemplate = null, Guid? FolderId = null);

/// <summary>Creates a board, empty or with a copy of one of the user's templates or of a pack's.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Create)]
public sealed class CreateBoardCommand(CreateBoardInput input) : CommandBase<CreateBoardInput, BoardDto>(input);
