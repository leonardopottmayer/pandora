using System.Text.Json;
using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The text and fill styles every item with text shares, the lock (W1 D2) and the free <c>text</c> type (W1 D1). Checked
/// on whole-document saves and on agents' edits alike.
/// </summary>
public static class BoardStyle
{
    /// <summary>A free text item: text on the board, its height following its text (W1 D1).</summary>
    public const string Text = "text";

    /// <summary>The sizes a text is drawn at; <c>auto</c> shrinks a sticky note's text to fit it (W1 D3).</summary>
    public static readonly IReadOnlyList<string> FontSizes = ["s", "m", "l", "xl", "auto"];

    public static readonly IReadOnlyList<string> VerticalAlignments = ["top", "middle", "bottom"];

    /// <summary>The font families (W1 D6): the app's, a serif, a monospace and a handwriting one.</summary>
    public static readonly IReadOnlyList<string> Fonts = ["sans", "serif", "mono", "hand"];

    public const double MinFillOpacity = 0.1;

    /// <summary>The first problem of an item's lock and shared styles, or null.</summary>
    public static string? Check(JsonObject item)
    {
        if (item["locked"] is { } locked && locked.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
            return "locked must be true or false";
        if (item["style"] is not JsonObject style) return null;
        if (style["fillOpacity"] is { } opacity
            && (!BoardDocument.IsNumber(opacity, out var value) || value < MinFillOpacity || value > 1))
            return $"fillOpacity must be a number from {MinFillOpacity} to 1";
        if (style["valign"] is { } valign && !VerticalAlignments.Contains(BoardDocument.AsString(valign)))
            return "valign must be top, middle or bottom";
        if (style["font"] is { } font && !Fonts.Contains(BoardDocument.AsString(font)))
            return "font must be sans, serif, mono or hand";
        if (style["fontSize"] is { } size && !FontSizes.Contains(BoardDocument.AsString(size)))
            return "fontSize must be s, m, l, xl or auto";
        return null;
    }

    /// <summary>
    /// The board's own settings (W1 D4), the document's top-level <c>board</c> object: <c>background</c> (a color or
    /// <c>none</c>), <c>view</c>, the board rectangle the web fits on opening, <c>lineJumps</c> (W2 D4) and <c>layers</c> (W5 D3).
    /// </summary>
    public static string? CheckBoard(JsonNode? board)
    {
        if (board is null) return null;
        if (board is not JsonObject settings) return "board must be an object";
        if (settings["background"] is { } background && BoardDocument.AsString(background) is var color
            && color != "none" && !BoardItems.IsColor(color))
            return "board.background must be a palette color, #rrggbb or none";
        if (settings["view"] is { } view && CheckView(view) is { } problem) return problem;
        if (settings["lineJumps"] is { } jumps && jumps.GetValueKind() is not (JsonValueKind.True or JsonValueKind.False))
            return "board.lineJumps must be true or false";
        return BoardLinks.CheckLayers(settings["layers"]);
    }

    private static string? CheckView(JsonNode view)
    {
        if (view is not JsonObject box) return "board.view must be an object";
        foreach (var field in new[] { "x", "y" })
            if (!BoardDocument.IsNumber(box[field], out _)) return $"board.view.{field} must be a number";
        foreach (var field in new[] { "w", "h" })
            if (!BoardDocument.IsNumber(box[field], out var size) || size <= 0) return $"board.view.{field} must be positive";
        return null;
    }

    /// <summary>
    /// Sets the board's settings; a null argument leaves that setting as it is, <paramref name="clearView"/> removes
    /// the view; <paramref name="lineJumps"/> false removes the setting (off is the default); <paramref name="layers"/>
    /// replaces the layers (W5 D3, <see cref="BoardLinks.SetLayers"/>).
    /// </summary>
    public static string? SetBoard(
        JsonObject document, string? background, BoardView? view, bool clearView, bool? lineJumps = null,
        IReadOnlyList<BoardLayer>? layers = null)
    {
        if (document["board"] is not JsonObject settings) document["board"] = settings = new JsonObject();
        if (background is not null) settings["background"] = background;
        if (lineJumps == true) settings["lineJumps"] = true;
        else if (lineJumps == false) settings.Remove("lineJumps");
        if (clearView) settings.Remove("view");
        else if (view is not null)
            settings["view"] = new JsonObject { ["x"] = view.X, ["y"] = view.Y, ["w"] = view.W, ["h"] = view.H };
        if (layers is not null && BoardLinks.SetLayers(document, layers) is { } problem) return problem;
        if (settings.Count == 0) document.Remove("board");
        return CheckBoard(document["board"]);
    }
}

/// <summary>The board rectangle a board opens on (W1 D4), in board units.</summary>
public sealed record BoardView(double X, double Y, double W, double H);
