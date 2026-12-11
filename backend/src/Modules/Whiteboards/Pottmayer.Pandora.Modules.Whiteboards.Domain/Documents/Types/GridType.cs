using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A table: an optional <c>title</c>, then <c>cells</c>, rows of cells each holding rich <c>text</c> and its own
/// <c>fill</c>. <c>columns</c> are the columns' widths as proportions; <c>header</c> tints the first row.
/// </summary>
public sealed class GridType : IBoardItemType
{
    public const int MaxRows = 50;
    public const int MaxColumns = 20;
    public const int MaxTitleLength = 200;

    private static readonly string[] Keys = ["title", "cells", "columns", "header", "style"];
    private static readonly string[] CellKeys = ["text", "fill"];
    private static readonly StyleField[] Style =
        [ItemStyle.Fill, ItemStyle.FillOpacity, ItemStyle.FontSize, ItemStyle.Font, ItemStyle.Align];

    public string Name => "grid";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > MaxTitleLength))
            return $"data.title must be a string of at most {MaxTitleLength} characters";
        if (data["header"] is { } header && !Json.IsBool(header)) return "data.header must be true or false";

        if (data["columns"] is not JsonArray columns || columns.Count is 0 or > MaxColumns
            || columns.Any(c => !Json.IsNumber(c, out var w) || w <= 0))
            return $"data.columns must be 1 to {MaxColumns} widths above 0";
        if (data["cells"] is not JsonArray rows || rows.Count is 0 or > MaxRows)
            return $"data.cells must be 1 to {MaxRows} rows";
        for (var r = 0; r < rows.Count; r++)
        {
            if (rows[r] is not JsonArray row || row.Count != columns.Count)
                return $"data.cells[{r}] must be a row of {columns.Count} cells, one per column";
            for (var c = 0; c < row.Count; c++)
                if (CheckCell(row[c]) is { } problem) return $"data.cells[{r}][{c}]: {problem}";
        }
        return ItemStyle.Check(data["style"], Style);
    }

    private static string? CheckCell(JsonNode? node)
    {
        if (node is not JsonObject cell) return "a cell must be an object";
        if (Json.UnknownKey(cell, CellKeys) is { } extra) return $"a cell has no field {extra}; it takes {Json.List(CellKeys)}";
        if (cell["text"] is { } text && RichText.Check(text) is { } problem) return problem;
        if (cell["fill"] is { } fill && !BoardColors.IsColor(Json.AsString(fill))) return "fill must be a palette color or #rrggbb";
        return null;
    }
}
