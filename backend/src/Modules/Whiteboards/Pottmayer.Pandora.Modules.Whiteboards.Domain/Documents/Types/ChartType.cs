using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A chart the board draws from its own numbers: a <c>kind</c> (column, bar, line, area, pie or donut), its
/// <c>categories</c> and its <c>series</c>, each with one value (or <c>null</c>) per category.
/// </summary>
public sealed partial class ChartType : IBoardItemType
{
    public const int MaxCategories = 50;
    public const int MaxSeries = 10;
    public const int MaxNameLength = 100;
    public const int MaxTitleLength = 200;

    private static readonly string[] Keys = ["kind", "stacked", "title", "categories", "series", "legend", "labels", "style"];
    private static readonly string[] Kinds = ["column", "bar", "line", "area", "pie", "donut"];
    private static readonly string[] SeriesKeys = ["id", "name", "values", "color"];
    private static readonly StyleField[] Style = [ItemStyle.FontSize, ItemStyle.Font];

    public string Name => "chart";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (data["kind"] is null || !Json.AbsentOrOneOf(data["kind"], Kinds)) return $"data.kind must be {Json.List(Kinds)}";
        foreach (var flag in (string[])["stacked", "legend", "labels"])
            if (data[flag] is { } node && !Json.IsBool(node)) return $"data.{flag} must be true or false";
        if (data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > MaxTitleLength))
            return $"data.title must be text of up to {MaxTitleLength} characters";
        if (data["categories"] is not JsonArray categories || categories.Count is 0 or > MaxCategories)
            return $"data.categories must be a list of 1 to {MaxCategories} names";
        for (var i = 0; i < categories.Count; i++)
            if (Json.AsString(categories[i]) is not { } name || name.Length > MaxNameLength)
                return $"data.categories[{i}] must be text of up to {MaxNameLength} characters";
        if (CheckSeries(data["series"], categories.Count) is { } seriesProblem) return seriesProblem;
        return ItemStyle.Check(data["style"], Style);
    }

    private static string? CheckSeries(JsonNode? node, int count)
    {
        if (node is not JsonArray list || list.Count is 0 or > MaxSeries) return $"data.series must be a list of 1 to {MaxSeries} series";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.series[{i}]";
            if (list[i] is not JsonObject series) return $"{at} must be an object";
            if (Json.UnknownKey(series, SeriesKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(SeriesKeys)}";
            if (Json.AsString(series["id"]) is not { } id || !Id().IsMatch(id)) return $"{at}.id must be 1 to 40 letters, digits, - or _";
            if (!ids.Add(id)) return $"{at}.id {id} is used twice";
            if (Json.AsString(series["name"]) is not { } name || name.Length > MaxNameLength) return $"{at}.name must be text of up to {MaxNameLength} characters";
            if (series["color"] is { } color && !BoardColors.IsColor(Json.AsString(color))) return $"{at}.color must be a palette color or #rrggbb";
            if (series["values"] is not JsonArray values || values.Count != count)
                return $"{at}.values must be a list of {count} values, one per category";
            for (var v = 0; v < values.Count; v++)
                if (values[v] is not null && !Json.IsNumber(values[v], out _)) return $"{at}.values[{v}] must be a number or null";
        }
        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,40}$")]
    private static partial Regex Id();
}
