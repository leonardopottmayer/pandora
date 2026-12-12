using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents;

/// <summary>
/// The board's own settings, the document's optional top-level <c>board</c> object: <c>background</c> (a color or
/// <c>none</c>), <c>view</c> (the board rectangle the web fits on opening), <c>lineJumps</c> (connectors hop over
/// each other where they cross), <c>dialect</c> (the database whose column types the web suggests) and <c>layers</c>
/// (named layers, <c>{ id, name, hidden?, locked? }</c>, that items name in their <c>layer</c>).
/// </summary>
public static partial class BoardSettings
{
    private static readonly string[] Keys = ["background", "view", "lineJumps", "dialect", "layers"];
    private static readonly string[] LayerKeys = ["id", "name", "hidden", "locked"];

    public const int MaxLayers = 20;
    public const int MaxLayerName = 100;

    /// <summary>The ids of the board's layers (the settings already checked).</summary>
    public static HashSet<string> LayerIds(JsonNode? board) =>
        board?["layers"] is JsonArray layers ? [.. layers.Select(l => Json.AsString(l?["id"])!)] : [];

    public static readonly IReadOnlyList<string> Dialects = ["postgresql", "mysql", "sqlserver", "oracle", "sqlite"];

    public static string? Check(JsonNode? board)
    {
        if (board is null) return null;
        if (board is not JsonObject settings) return "board must be an object";
        if (Json.UnknownKey(settings, Keys) is { } extra) return $"board has no field {extra}";
        if (settings["background"] is { } background && Json.AsString(background) is var color
            && color != BoardColors.None && !BoardColors.IsColor(color))
            return "board.background must be a palette color, #rrggbb or none";
        if (settings["lineJumps"] is { } jumps && !Json.IsBool(jumps)) return "board.lineJumps must be true or false";
        if (!Json.AbsentOrOneOf(settings["dialect"], Dialects)) return $"board.dialect must be {Json.List(Dialects)}";
        if (CheckLayers(settings["layers"]) is { } layerProblem) return layerProblem;
        if (settings["view"] is not { } view) return null;
        if (view is not JsonObject box || Json.UnknownKey(box, ["x", "y", "w", "h"]) is not null)
            return "board.view must be { x, y, w, h }";
        if (!Json.IsNumber(box["x"], out _) || !Json.IsNumber(box["y"], out _)) return "board.view.x and y must be numbers";
        return Json.IsNumber(box["w"], out var w) && w > 0 && Json.IsNumber(box["h"], out var h) && h > 0
            ? null
            : "board.view.w and h must be positive";
    }

    private static string? CheckLayers(JsonNode? node)
    {
        if (node is null) return null;
        if (node is not JsonArray layers || layers.Count > MaxLayers) return $"board.layers must be an array of up to {MaxLayers} layers";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in layers)
        {
            if (value is not JsonObject layer) return "a layer must be an object";
            if (Json.UnknownKey(layer, LayerKeys) is { } extra) return $"a layer has no field {extra}; it takes {Json.List(LayerKeys)}";
            if (Json.AsString(layer["id"]) is not { } id || !Id().IsMatch(id)) return "a layer's id must be 1 to 40 letters, digits, _ or -";
            if (!ids.Add(id)) return $"the layer id {id} is repeated";
            if (Json.AsString(layer["name"]) is not { Length: > 0 and <= MaxLayerName })
                return $"a layer's name must be 1 to {MaxLayerName} characters";
            if (layer["hidden"] is { } hidden && !Json.IsBool(hidden)) return "a layer's hidden must be true or false";
            if (layer["locked"] is { } locked && !Json.IsBool(locked)) return "a layer's locked must be true or false";
        }

        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,40}$")]
    private static partial Regex Id();
}
