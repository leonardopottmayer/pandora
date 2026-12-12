using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Importing;

public enum DiagramFormat { Mermaid, Drawio }

/// <summary>What an import made: items placed from (0, 0) and what was left out.</summary>
public sealed record ImportedDiagram(JsonArray Items, IReadOnlyList<string> Warnings);

/// <summary>Turns Mermaid code or a draw.io file into board items, checked as a board document before they are given out.</summary>
public sealed class DiagramImport(BoardItemTypes types)
{
    public const int MaxSourceLength = 500 * 1024;

    public Result<ImportedDiagram> Run(DiagramFormat format, string? source)
    {
        if (string.IsNullOrWhiteSpace(source)) return Fail("the source is empty");
        if (source.Length > MaxSourceLength) return Fail($"the source is over {MaxSourceLength / 1024} KB");

        var builder = new DiagramBuilder();
        try
        {
            if (format == DiagramFormat.Mermaid) MermaidImport.Run(source, builder);
            else DrawioImport.Run(source, builder);
        }
        catch (ImportException e)
        {
            return Fail(e.Message);
        }

        if (builder.Items.Count == 0) return Fail(builder.Warnings.FirstOrDefault() ?? "nothing in it could be drawn");
        var items = new JsonArray([.. builder.Items]);
        var document = new JsonObject { ["version"] = 1, ["board"] = new JsonObject(), ["items"] = items.DeepClone() };
        // An importer that makes a bad item is our bug; say what it was rather than hand it on.
        var check = BoardDocument.Parse(document.ToJsonString(), types);
        return check.IsFailure
            ? Result<ImportedDiagram>.Failure([.. check.Errors])
            : Result<ImportedDiagram>.Success(new ImportedDiagram(items, builder.Warnings));
    }

    private static Result<ImportedDiagram> Fail(string problem) => Result<ImportedDiagram>.Failure([BoardErrors.ImportFailed(problem)]);
}
