using System.Text.Json;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// Structured items (W6): a code block (<c>code</c>, <c>language</c>; its colors are the web's), a grid (an optional
/// <c>title</c>, <c>cells</c> as rows of <c>{ text, fill }</c>, <c>columns</c> as width proportions, <c>header</c>) and a
/// flip card (front <c>text</c>, <c>back</c>, <c>flipped</c>; <c>style.backFill</c>). Heights are first guesses: the web
/// works out the real ones from the content when it draws them.
/// </summary>
public static class BoardStructured
{
    public const string Code = "code";
    public const string Grid = "grid";
    public const string Card = "card";
    public const int MaxCodeLength = 20_000;
    public const int MaxRows = 50;
    public const int MaxColumns = 20;
    public const int MaxTitleLength = 200;

    /// <summary>The languages a code block is colored in, as the web registers them.</summary>
    public static readonly IReadOnlyList<string> Languages =
    [
        "plaintext", "bash", "c", "cpp", "csharp", "css", "dockerfile", "go", "html", "java", "javascript", "json", "kotlin",
        "markdown", "php", "python", "ruby", "rust", "sql", "swift", "typescript", "yaml",
    ];

    public static readonly IReadOnlyList<string> CodeThemes = ["board", "dark"];

    // The web's layout (engine items/code and items/grid), for first heights.
    private const double CodeTop = 30, CodeBottom = 12, CodeLine = 20;
    private const double TitleHeight = 40, CellLine = 14 * 1.3, CellPadding = 8;

    public static bool Is(string? type) => type is Code or Grid or Card;

    /// <summary>The first W6 field an item of another type was given, as a problem; null when there is none.</summary>
    public static string? Misplaced(string type, string? code, string? language, bool? lineNumbers, string? codeTheme,
        JsonNode? cells, IReadOnlyList<double>? columns, bool? header, JsonNode? back, bool? flipped, string? backFill)
    {
        if (type != Code && ((code ?? language ?? codeTheme) is not null || lineNumbers is not null))
            return "code, language, lineNumbers and codeTheme are for code blocks";
        if (type != Grid && (cells is not null || columns is not null || header is not null)) return "cells, columns and header are for grids";
        if (type != Card && (back is not null || flipped is not null || backFill is not null)) return "back, flipped and backFill are for flip cards";
        return null;
    }

    /// <summary>A new code block, grid or flip card from an agent.</summary>
    public static Result<JsonObject> New(NewBoardItem n, string id, double z)
    {
        if (Misplaced(n.Type, n.Code, n.Language, n.LineNumbers, n.CodeTheme, n.Cells, n.Columns, n.Header, n.Back, n.Flipped, n.BackFill) is { } misplaced)
            return Fail(misplaced);
        if (n.Shape is not null || n.Stroke is not null || n.From is not null || n.To is not null || n.Routing is not null
            || n.Label is not null || n.Order is not null || n.Sections is not null || n.Image is not null || n.Points is not null
            || n.Lanes is not null || n.Icon is not null)
            return Fail($"a {n.Type} takes its box, its own fields, fill, align, font and fontSize");
        if (n.X is not { } x || n.Y is not { } y) return Fail($"a {n.Type} needs x and y");
        if (n.Type != Grid && n.Title is not null) return Fail("title is for frames, swimlanes and grids");
        if (n.Type == Code && (n.Text is not null || n.Fill is not null || n.Align is not null))
            return Fail("a code block's text is code");

        var item = new JsonObject { ["id"] = id, ["type"] = n.Type, ["x"] = x, ["y"] = y, ["rotation"] = 0, ["z"] = z };
        var style = new JsonObject();
        if (n.Fill is not null) style["fill"] = n.Fill;
        if (n.Align is not null) style["align"] = n.Align;
        switch (n.Type)
        {
            case Code:
                item["code"] = n.Code ?? string.Empty;
                item["language"] = n.Language ?? "plaintext";
                if (n.LineNumbers == true) style["lineNumbers"] = true;
                if (n.CodeTheme is not null) style["codeTheme"] = n.CodeTheme;
                break;
            case Grid:
                if (n.Title is not null) item["title"] = n.Title;
                var cells = ReadCells(n.Cells ?? EmptyCells(3, n.Columns?.Count ?? 3));
                if (!cells.IsSuccess) return Result<JsonObject>.Failure(cells.Errors);
                item["cells"] = cells.Value;
                var width = ((JsonArray)cells.Value![0]!).Count;
                item["columns"] = new JsonArray([.. (n.Columns ?? Enumerable.Repeat(1.0, width).ToList()).Select(c => (JsonNode)c)]);
                if (n.Header ?? true) item["header"] = true;
                style["fill"] ??= "white";
                style["fontSize"] = "s";
                style["align"] ??= "left";
                break;
            case Card:
                var front = n.Text is null ? Result<JsonArray>.Success([]) : BoardText.Read(n.Text);
                if (!front.IsSuccess) return Result<JsonObject>.Failure(front.Errors);
                var back = n.Back is null ? Result<JsonArray>.Success([]) : BoardText.Read(n.Back);
                if (!back.IsSuccess) return Result<JsonObject>.Failure(back.Errors);
                item["text"] = front.Value;
                item["back"] = back.Value;
                if (n.Flipped == true) item["flipped"] = true;
                style["fill"] ??= "white";
                style["backFill"] = n.BackFill ?? "yellow";
                style["fontSize"] = "auto";
                break;
        }

        item["style"] = style;
        item["w"] = n.W ?? (n.Type == Card ? 240 : 480);
        item["h"] = n.H ?? Height(item);
        return Check(item) is { } problem ? Fail(problem) : Result<JsonObject>.Success(item);
    }

    /// <summary>Changes a code block, grid or flip card: its box, its own fields and its styles.</summary>
    public static Error? Update(JsonObject item, BoardItemChange c)
    {
        var type = BoardDocument.AsString(item["type"])!;
        if (Misplaced(type, c.Code, c.Language, c.LineNumbers, c.CodeTheme, c.Cells, c.Columns, c.Header, c.Back, c.Flipped, c.BackFill) is { } misplaced)
            return BoardErrors.InvalidItem($"{c.Id}: {misplaced}");
        if (c.Shape is not null || c.Stroke is not null || c.From is not null || c.To is not null || c.Routing is not null
            || c.Label is not null || c.Order is not null || c.Sections is not null || c.Points is not null || c.Lanes is not null
            || c.Direction is not null || c.Icon is not null || c.StrokeWidth is not null || c.Dash is not null
            || c.StartArrow is not null || c.EndArrow is not null || c.Waypoints is not null)
            return BoardErrors.InvalidItem($"{c.Id} is a {type}: change its box, its own fields, fill, align, font or fontSize");
        if (type != Grid && c.Title is not null) return BoardErrors.InvalidItem($"{c.Id} is not a frame, a swimlane or a grid");
        if (type == Code && (c.Text is not null || c.Fill is not null || c.Align is not null))
            return BoardErrors.InvalidItem($"{c.Id} is a code block: its text is code");

        if (c.X is { } x) item["x"] = x;
        if (c.Y is { } y) item["y"] = y;
        if (c.W is { } w) item["w"] = w;
        if (c.H is { } h) item["h"] = h;
        if (c.Rotation is { } r) item["rotation"] = ((r % 360) + 360) % 360;
        if (item["style"] is not JsonObject style) item["style"] = style = new JsonObject();
        if (c.Fill is not null) style["fill"] = c.Fill;
        if (c.Align is not null) style["align"] = c.Align;
        if (c.Code is not null) item["code"] = c.Code;
        if (c.Language is not null) item["language"] = c.Language;
        if (c.LineNumbers is { } numbers)
        {
            if (numbers) style["lineNumbers"] = true;
            else style.Remove("lineNumbers");
        }

        if (c.CodeTheme is not null) style["codeTheme"] = c.CodeTheme;
        if (c.Title is not null)
        {
            if (c.Title.Length == 0) item.Remove("title");
            else item["title"] = c.Title;
        }

        if (c.Cells is not null)
        {
            var cells = ReadCells(c.Cells);
            if (!cells.IsSuccess) return cells.Errors[0];
            item["cells"] = cells.Value;
            // New cells wider or narrower than the columns: even columns again.
            var width = ((JsonArray)cells.Value![0]!).Count;
            if (c.Columns is null && (item["columns"] as JsonArray)?.Count != width)
                item["columns"] = new JsonArray([.. Enumerable.Range(0, width).Select(_ => (JsonNode)1.0)]);
        }

        if (c.Columns is not null) item["columns"] = new JsonArray([.. c.Columns.Select(v => (JsonNode)v)]);
        if (c.Header is { } header)
        {
            if (header) item["header"] = true;
            else item.Remove("header");
        }

        if (c.Text is not null)
        {
            var text = BoardText.Read(c.Text);
            if (!text.IsSuccess) return text.Errors[0];
            item["text"] = text.Value;
        }

        if (c.Back is not null)
        {
            var back = BoardText.Read(c.Back);
            if (!back.IsSuccess) return back.Errors[0];
            item["back"] = back.Value;
        }

        if (c.Flipped is { } flipped)
        {
            if (flipped) item["flipped"] = true;
            else item.Remove("flipped");
        }

        if (c.BackFill is not null) style["backFill"] = c.BackFill;
        // Content that changes the height, with no height given: a first guess again.
        if (c.H is null && (c.Code is not null || c.Cells is not null)) item["h"] = Height(item);
        return Check(item) is { } problem ? BoardErrors.InvalidItem($"{c.Id}: {problem}") : null;
    }

    /// <summary>The first problem of a code block, grid or flip card as stored (a whole save or an agent's edit), or null.</summary>
    public static string? Check(JsonObject item)
    {
        switch (BoardDocument.AsString(item["type"]))
        {
            case Code:
                if (item["code"] is { } code && (BoardDocument.AsString(code) is not { } text || text.Length > MaxCodeLength))
                    return $"code must be a string of at most {MaxCodeLength} characters";
                if (item["language"] is { } language && !Languages.Contains(BoardDocument.AsString(language)))
                    return $"language must be one of {string.Join(", ", Languages)}";
                if (item["style"]?["codeTheme"] is { } theme && !CodeThemes.Contains(BoardDocument.AsString(theme)))
                    return "codeTheme must be board or dark";
                if (item["style"]?["lineNumbers"] is { } numbers && numbers.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
                    return "lineNumbers must be true or false";
                return null;
            case Grid:
                if (item["title"] is { } title && (BoardDocument.AsString(title) is not { } name || name.Length > MaxTitleLength))
                    return $"title must be a string of at most {MaxTitleLength} characters";
                if (item["cells"] is not JsonArray rows || rows.Count is 0 or > MaxRows)
                    return $"cells must be 1 to {MaxRows} rows";
                if (item["columns"] is not JsonArray columns || columns.Count is 0 or > MaxColumns
                    || columns.Any(c => !BoardDocument.IsNumber(c, out var v) || v <= 0))
                    return $"columns must be 1 to {MaxColumns} positive widths";
                for (var r = 0; r < rows.Count; r++)
                {
                    if (rows[r] is not JsonArray row || row.Count != columns.Count)
                        return $"cells[{r}] must have one cell per column ({columns.Count})";
                    for (var c = 0; c < row.Count; c++)
                    {
                        if (row[c] is not JsonObject cell) return $"cells[{r}][{c}] must be an object";
                        if (cell["text"] is { } cellText && BoardText.Check(cellText) is { } textProblem) return $"cells[{r}][{c}].text: {textProblem}";
                        if (cell["fill"] is { } fill && !BoardItems.IsColor(BoardDocument.AsString(fill)))
                            return $"cells[{r}][{c}].fill must be a palette color or #rrggbb";
                    }
                }

                return item["header"] is { } header && header.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False)
                    ? "header must be true or false"
                    : null;
            case Card:
                if (item["back"] is { } back && BoardText.Check(back) is { } backProblem) return $"back: {backProblem}";
                if (item["flipped"] is { } turned && turned.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
                    return "flipped must be true or false";
                return item["style"]?["backFill"] is { } backFill && !BoardItems.IsColor(BoardDocument.AsString(backFill))
                    ? "backFill must be a palette color or #rrggbb"
                    : null;
            default:
                return null;
        }
    }

    /// <summary>
    /// What a code block, grid or flip card says, as plain text: the code; the title, then a line per row with its cells
    /// between <c> | </c>; the front, then the back after <c>back: </c>.
    /// </summary>
    public static string PlainText(JsonObject item)
    {
        switch (BoardDocument.AsString(item["type"]))
        {
            case Code:
                return BoardDocument.AsString(item["code"]) ?? string.Empty;
            case Grid:
                var lines = new List<string>();
                if (BoardDocument.AsString(item["title"]) is { Length: > 0 } title) lines.Add(title);
                if (item["cells"] is JsonArray rows)
                    lines.AddRange(rows.OfType<JsonArray>().Select(row =>
                        string.Join(" | ", row.Select(cell => BoardText.PlainText(cell?["text"]).Replace("\n", " ")))));
                return string.Join('\n', lines);
            case Card:
                var front = BoardText.PlainText(item["text"]);
                var back = BoardText.PlainText(item["back"]);
                return back.Length == 0 ? front : $"{front}\nback: {back}";
            default:
                return string.Empty;
        }
    }

    /// <summary>
    /// Rows of cells from an agent: each cell a plain string, rich-text blocks, or <c>{ text, fill }</c>; every row as
    /// long as the longest (short ones filled with empty cells).
    /// </summary>
    private static Result<JsonArray> ReadCells(JsonNode node)
    {
        if (node is not JsonArray rows || rows.Count is 0 or > MaxRows) return Fail<JsonArray>($"cells must be 1 to {MaxRows} rows");
        var width = rows.Max(r => (r as JsonArray)?.Count ?? 0);
        if (width is 0 or > MaxColumns) return Fail<JsonArray>($"a row must have 1 to {MaxColumns} cells");
        var result = new JsonArray();
        for (var r = 0; r < rows.Count; r++)
        {
            if (rows[r] is not JsonArray row) return Fail<JsonArray>($"cells[{r}] must be a list of cells");
            var cells = new JsonArray();
            for (var c = 0; c < width; c++)
            {
                var given = c < row.Count ? row[c] : null;
                var cell = new JsonObject();
                var source = given is JsonObject o ? o["text"] : given;
                if (given is JsonObject withFill && withFill["fill"] is { } fill) cell["fill"] = fill.DeepClone();
                if (source is not null)
                {
                    var text = BoardText.Read(source);
                    if (!text.IsSuccess) return Result<JsonArray>.Failure(text.Errors);
                    if (text.Value!.Count > 0) cell["text"] = text.Value;
                }

                cells.Add(cell);
            }

            result.Add(cells);
        }

        return Result<JsonArray>.Success(result);
    }

    private static JsonArray EmptyCells(int rows, int columns) =>
        new([.. Enumerable.Range(0, rows).Select(_ => (JsonNode)new JsonArray([.. Enumerable.Range(0, columns).Select(_ => (JsonNode)new JsonObject())]))]);

    /// <summary>A first height: a code block's lines; a grid's title and a row per cell's paragraphs; a card's own.</summary>
    private static double Height(JsonObject item)
    {
        switch (BoardDocument.AsString(item["type"]))
        {
            case Code:
                var lines = (BoardDocument.AsString(item["code"]) ?? string.Empty).Split('\n').Length;
                return CodeTop + lines * CodeLine + CodeBottom;
            case Grid:
                var rows = (item["cells"] as JsonArray)?.OfType<JsonArray>()
                    .Sum(row => Math.Max(1, row.Max(cell => (cell?["text"] as JsonArray)?.Count ?? 0)) * CellLine + CellPadding * 2) ?? 0;
                return Math.Ceiling(TitleHeight + rows);
            default:
                return 160;
        }
    }

    private static Result<JsonObject> Fail(string problem) => Fail<JsonObject>(problem);

    private static Result<T> Fail<T>(string problem) => Result<T>.Failure([BoardErrors.InvalidItem(problem)]);
}
