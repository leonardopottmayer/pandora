using System.Text.Json;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;

/// <summary>An import's items in the document's format, placed from (0, 0), and what was left out.</summary>
public sealed record ImportedDiagramDto(JsonElement Items, IReadOnlyList<string> Warnings)
{
    public static ImportedDiagramDto From(ImportedDiagram diagram) => new(JsonSerializer.SerializeToElement(diagram.Items), diagram.Warnings);
}

/// <summary>An import added to a board: the new items' ids, what was left out, the board's version after.</summary>
public sealed record DiagramAddedDto(IReadOnlyList<string> Ids, IReadOnlyList<string> Warnings, int Version);
