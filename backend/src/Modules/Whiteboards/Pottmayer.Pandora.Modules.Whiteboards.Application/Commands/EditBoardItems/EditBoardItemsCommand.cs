using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.EditBoardItems;

public enum BoardItemsEdit { Add, Update, Delete }

/// <param name="Edit">What to do with <paramref name="Payload"/>.</param>
/// <param name="Payload">
/// JSON: for Add, an array of items in the document's format; for Update, an array of changes by id; for Delete, an
/// array of ids.
/// </param>
public sealed record EditBoardItemsInput(Guid UserId, Guid BoardId, BoardItemsEdit Edit, string Payload);

/// <summary>An agent's item-level change to a board, in the document's own format (<see cref="Domain.Documents.BoardEdits"/>).</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class EditBoardItemsCommand(EditBoardItemsInput input) : CommandBase<EditBoardItemsInput, BoardItemsEditedDto>(input);
