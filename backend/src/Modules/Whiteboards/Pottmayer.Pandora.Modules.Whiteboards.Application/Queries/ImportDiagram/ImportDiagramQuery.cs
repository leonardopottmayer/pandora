using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.ImportDiagram;

public sealed record ImportDiagramInput(Guid UserId, DiagramFormat Format, string Source);

/// <summary>Mermaid code or a draw.io file as board items placed from (0, 0); no board changes.</summary>
[RequiresPermission(WhiteboardsPermissions.Boards.Update)]
public sealed class ImportDiagramQuery(ImportDiagramInput input) : QueryBase<ImportDiagramInput, ImportedDiagramDto>(input);
