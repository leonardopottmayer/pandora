using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A customer journey map: <c>stages</c> across, <c>lanes</c> down. A text lane holds a note per stage in
/// <c>cells</c> (lane id → stage id → text); an emotion lane draws <c>scores</c> (stage id → −2 to 2) as a curve.
/// </summary>
public sealed partial class JourneyType : IBoardItemType
{
    public const int MaxStages = 20;
    public const int MaxLanes = 12;
    public const int MaxCellLength = 500;
    public const int MaxNameLength = 100;
    public const int MaxTitleLength = 200;

    private static readonly string[] Keys = ["title", "stages", "lanes", "cells", "scores", "style"];
    private static readonly string[] StageKeys = ["id", "name"];
    private static readonly string[] LaneKeys = ["id", "name", "kind", "color"];
    private static readonly string[] LaneKinds = ["text", "emotion"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.FontSize, ItemStyle.Font];

    public string Name => "journey";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > MaxTitleLength))
            return $"data.title must be text of up to {MaxTitleLength} characters";
        if (CheckList(data["stages"], "stages", MaxStages, StageKeys, out var stages) is { } stageProblem) return stageProblem;
        if (CheckList(data["lanes"], "lanes", MaxLanes, LaneKeys, out var lanes) is { } laneProblem) return laneProblem;
        var textLanes = new HashSet<string>(StringComparer.Ordinal);
        foreach (var lane in ((JsonArray)data["lanes"]!).OfType<JsonObject>())
        {
            if (lane["kind"] is null || !Json.AbsentOrOneOf(lane["kind"], LaneKinds)) return $"a lane's kind must be {Json.List(LaneKinds)}";
            if (lane["color"] is { } color && !BoardColors.IsColor(Json.AsString(color))) return "a lane's color must be a palette color or #rrggbb";
            if (Json.AsString(lane["kind"]) == "text") textLanes.Add(Json.AsString(lane["id"])!);
        }

        if (data["cells"] is { } cells)
        {
            if (cells is not JsonObject byLane) return "data.cells must be an object of lane id → stage id → text";
            foreach (var (lane, row) in byLane)
            {
                if (!textLanes.Contains(lane)) return $"data.cells.{lane} must name a text lane";
                if (row is not JsonObject byStage) return $"data.cells.{lane} must be an object of stage id → text";
                foreach (var (stage, value) in byStage)
                {
                    if (!stages.Contains(stage)) return $"data.cells.{lane}.{stage} must name a stage";
                    if (Json.AsString(value) is not { } note || note.Length > MaxCellLength)
                        return $"data.cells.{lane}.{stage} must be text of up to {MaxCellLength} characters";
                }
            }
        }

        if (data["scores"] is { } scores)
        {
            if (scores is not JsonObject byStage) return "data.scores must be an object of stage id → score";
            foreach (var (stage, value) in byStage)
            {
                if (!stages.Contains(stage)) return $"data.scores.{stage} must name a stage";
                if (!Json.IsNumber(value, out var score) || score < -2 || score > 2) return $"data.scores.{stage} must be a number from -2 to 2";
            }
        }

        return ItemStyle.Check(data["style"], Style);
    }

    /// <summary>A list of 1 to <paramref name="max"/> objects with unique ids and names.</summary>
    internal static string? CheckList(JsonNode? node, string name, int max, string[] keys, out HashSet<string> ids)
    {
        ids = new(StringComparer.Ordinal);
        if (node is not JsonArray list || list.Count is 0 || list.Count > max) return $"data.{name} must be a list of 1 to {max}";
        foreach (var value in list)
        {
            if (value is not JsonObject entry) return $"data.{name} must hold objects";
            if (Json.UnknownKey(entry, keys) is { } extra) return $"an entry of data.{name} has no field {extra}; it takes {Json.List(keys)}";
            if (Json.AsString(entry["id"]) is not { } id || !Id().IsMatch(id)) return $"an id in data.{name} must be 1 to 40 letters, digits, - or _";
            if (!ids.Add(id)) return $"the id {id} is used twice in data.{name}";
            if (Json.AsString(entry["name"]) is not { } text || text.Length > MaxNameLength)
                return $"a name in data.{name} must be text of up to {MaxNameLength} characters";
        }

        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,40}$")]
    private static partial Regex Id();
}
