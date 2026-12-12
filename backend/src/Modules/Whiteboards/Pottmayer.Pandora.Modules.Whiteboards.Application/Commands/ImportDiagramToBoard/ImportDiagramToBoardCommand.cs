using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.ImportDiagramToBoard;

/// <param name="X">Where the diagram's top-left goes; with <paramref name="Y"/> left out, right of what the board holds.</param>
public sealed record ImportDiagramToBoardInput(Guid UserId, Guid BoardId, DiagramFormat Format, string Source, double? X, double? Y);

/// <summary>An agent's import: Mermaid or draw.io added to a board as items, one change like adding items.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class ImportDiagramToBoardCommand(ImportDiagramToBoardInput input) : CommandBase<ImportDiagramToBoardInput, DiagramAddedDto>(input);
