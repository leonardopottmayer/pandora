using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Services;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.ImportDiagramToBoard;

public sealed class ImportDiagramToBoardCommandHandler(DiagramImport import, BoardDocumentEditor editor)
    : CommandHandlerBase<ImportDiagramToBoardCommand, DiagramAddedDto>
{
    protected override async Task<Result<DiagramAddedDto>> HandleAsync(ImportDiagramToBoardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var imported = import.Run(input.Format, input.Source);
        if (imported.IsFailure) return Fail([.. imported.Errors]);

        var result = await editor.EditAsync(input.UserId, input.BoardId, document =>
        {
            var (x, y) = input.X is { } ax && input.Y is { } ay ? (ax, ay) : ImportPlacement.RightOf(document);
            return BoardEdits.Add(document, ImportPlacement.Place(imported.Value!.Items, x, y));
        }, ct);
        return result.IsFailure
            ? Fail([.. result.Errors])
            : Ok(new DiagramAddedDto(result.Value.Value, imported.Value!.Warnings, result.Value.Version));
    }
}
