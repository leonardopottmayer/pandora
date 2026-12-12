using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.ImportDiagram;

public sealed class ImportDiagramQueryHandler(DiagramImport import) : QueryHandlerBase<ImportDiagramQuery, ImportedDiagramDto>
{
    protected override Task<Result<ImportedDiagramDto>> HandleAsync(ImportDiagramQuery request, CancellationToken ct)
    {
        var result = import.Run(request.Input.Format, request.Input.Source);
        return Task.FromResult(result.IsFailure ? Fail([.. result.Errors]) : Ok(ImportedDiagramDto.From(result.Value!)));
    }
}
