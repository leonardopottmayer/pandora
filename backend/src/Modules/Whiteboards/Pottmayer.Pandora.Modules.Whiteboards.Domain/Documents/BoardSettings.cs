using System.Text.Json.Nodes;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The board's own settings, the document's optional top-level <c>board</c> object: <c>background</c> (a color or
/// <c>none</c>), <c>view</c> (the board rectangle the web fits on opening) and <c>lineJumps</c> (connectors hop over
/// each other where they cross).
/// </summary>
public static class BoardSettings
{
    private static readonly string[] Keys = ["background", "view", "lineJumps"];

    public static string? Check(JsonNode? board)
    {
        if (board is null) return null;
        if (board is not JsonObject settings) return "board must be an object";
        if (Json.UnknownKey(settings, Keys) is { } extra) return $"board has no field {extra}";
        if (settings["background"] is { } background && Json.AsString(background) is var color
            && color != BoardColors.None && !BoardColors.IsColor(color))
            return "board.background must be a palette color, #rrggbb or none";
        if (settings["lineJumps"] is { } jumps && !Json.IsBool(jumps)) return "board.lineJumps must be true or false";
        if (settings["view"] is not { } view) return null;
        if (view is not JsonObject box || Json.UnknownKey(box, ["x", "y", "w", "h"]) is not null)
            return "board.view must be { x, y, w, h }";
        if (!Json.IsNumber(box["x"], out _) || !Json.IsNumber(box["y"], out _)) return "board.view.x and y must be numbers";
        return Json.IsNumber(box["w"], out var w) && w > 0 && Json.IsNumber(box["h"], out var h) && h > 0
            ? null
            : "board.view.w and h must be positive";
    }
}
