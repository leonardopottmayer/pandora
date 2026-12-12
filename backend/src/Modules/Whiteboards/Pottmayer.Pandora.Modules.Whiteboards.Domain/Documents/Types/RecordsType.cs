using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// Records with typed <c>fields</c> the board shows in one <c>view</c> at a time: a table, a kanban grouped by a select,
/// a timeline from date fields or a 2×2 matrix from number fields. The first field is text: the record's name.
/// </summary>
public sealed partial class RecordsType : IBoardItemType
{
    public const int MaxFields = 20;
    public const int MaxOptions = 30;
    public const int MaxRecords = 500;
    public const int MaxNameLength = 100;
    public const int MaxTextLength = 1000;
    public const int MaxTitleLength = 200;

    private static readonly string[] Keys = ["title", "view", "fields", "records", "kanban", "timeline", "matrix", "style"];
    private static readonly string[] Views = ["table", "kanban", "timeline", "matrix"];
    private static readonly string[] FieldTypes = ["text", "number", "select", "tags", "date", "checkbox"];
    private static readonly string[] FieldKeys = ["id", "name", "type", "options"];
    private static readonly string[] OptionKeys = ["id", "name", "color"];
    private static readonly string[] RecordKeys = ["id", "values"];
    private static readonly string[] Scales = ["day", "week", "month"];
    private static readonly StyleField[] Style = [ItemStyle.FontSize, ItemStyle.Font];

    public string Name => "records";
    public bool HasBox => true;
    public bool HoldsItems => false;

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (data["view"] is null || !Json.AbsentOrOneOf(data["view"], Views)) return $"data.view must be {Json.List(Views)}";
        if (data["title"] is { } title && (Json.AsString(title) is not { } text || text.Length > MaxTitleLength))
            return $"data.title must be text of up to {MaxTitleLength} characters";
        if (CheckFields(data["fields"], out var fields) is { } fieldProblem) return fieldProblem;
        if (CheckRecords(data["records"], fields) is { } recordProblem) return recordProblem;
        return CheckViews(data, fields) ?? ItemStyle.Check(data["style"], Style);
    }

    private sealed record Field(string Type, HashSet<string> Options);

    private static string? CheckFields(JsonNode? node, out Dictionary<string, Field> fields)
    {
        fields = new(StringComparer.Ordinal);
        if (node is not JsonArray list || list.Count is 0 or > MaxFields) return $"data.fields must be a list of 1 to {MaxFields} fields";
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.fields[{i}]";
            if (list[i] is not JsonObject field) return $"{at} must be an object";
            if (Json.UnknownKey(field, FieldKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(FieldKeys)}";
            if (Json.AsString(field["id"]) is not { } id || !Id().IsMatch(id)) return $"{at}.id must be 1 to 40 letters, digits, - or _";
            if (fields.ContainsKey(id)) return $"{at}.id {id} is used twice";
            if (Json.AsString(field["name"]) is not { } name || name.Length > MaxNameLength) return $"{at}.name must be text of up to {MaxNameLength} characters";
            if (field["type"] is null || !Json.AbsentOrOneOf(field["type"], FieldTypes)) return $"{at}.type must be {Json.List(FieldTypes)}";
            var type = Json.AsString(field["type"])!;
            if (i == 0 && type != "text") return "data.fields[0] must be a text field: the record's name";
            var options = new HashSet<string>(StringComparer.Ordinal);
            if (type is "select" or "tags")
            {
                if (CheckOptions(field["options"], at, options) is { } problem) return problem;
            }
            else if (field["options"] is not null) return $"{at}.options are only for select and tags fields";
            fields[id] = new Field(type, options);
        }
        return null;
    }

    private static string? CheckOptions(JsonNode? node, string at, HashSet<string> ids)
    {
        if (node is not JsonArray list || list.Count is 0 or > MaxOptions) return $"{at}.options must be a list of 1 to {MaxOptions} options";
        for (var i = 0; i < list.Count; i++)
        {
            var o = $"{at}.options[{i}]";
            if (list[i] is not JsonObject option) return $"{o} must be an object";
            if (Json.UnknownKey(option, OptionKeys) is { } extra) return $"{o} has no field {extra}; it takes {Json.List(OptionKeys)}";
            if (Json.AsString(option["id"]) is not { } id || !Id().IsMatch(id)) return $"{o}.id must be 1 to 40 letters, digits, - or _";
            if (!ids.Add(id)) return $"{o}.id {id} is used twice";
            if (Json.AsString(option["name"]) is not { } name || name.Length > MaxNameLength) return $"{o}.name must be text of up to {MaxNameLength} characters";
            if (option["color"] is { } color && !BoardColors.IsColor(Json.AsString(color))) return $"{o}.color must be a palette color or #rrggbb";
        }
        return null;
    }

    private static string? CheckRecords(JsonNode? node, Dictionary<string, Field> fields)
    {
        if (node is not JsonArray list || list.Count > MaxRecords) return $"data.records must be a list of up to {MaxRecords} records";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.records[{i}]";
            if (list[i] is not JsonObject record) return $"{at} must be an object";
            if (Json.UnknownKey(record, RecordKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(RecordKeys)}";
            if (Json.AsString(record["id"]) is not { } id || !Id().IsMatch(id)) return $"{at}.id must be 1 to 40 letters, digits, - or _";
            if (!ids.Add(id)) return $"{at}.id {id} is used twice";
            if (record["values"] is not JsonObject values) return $"{at}.values must be an object";
            foreach (var (key, value) in values)
            {
                if (!fields.TryGetValue(key, out var field)) return $"{at}.values has no field {key}";
                if (value is not null && CheckValue(value, field) is { } expected) return $"{at}.values.{key} must be {expected}";
            }
        }
        return null;
    }

    /// <summary>What the value should be, when it is not that.</summary>
    private static string? CheckValue(JsonNode value, Field field) => field.Type switch
    {
        "text" => Json.AsString(value) is { Length: <= MaxTextLength } ? null : $"text of up to {MaxTextLength} characters",
        "number" => Json.IsNumber(value, out _) ? null : "a number",
        "checkbox" => Json.IsBool(value) ? null : "true or false",
        "date" => Json.AsString(value) is { } date && DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? null : "a date as YYYY-MM-DD",
        "select" => Json.AsString(value) is { } option && field.Options.Contains(option) ? null : "one of the field's option ids",
        _ => value is JsonArray tags && tags.All(t => Json.AsString(t) is { } tag && field.Options.Contains(tag)) && tags.Count == tags.Select(t => Json.AsString(t)).Distinct().Count()
            ? null : "a list of the field's option ids",
    };

    private static string? CheckViews(JsonObject data, Dictionary<string, Field> fields)
    {
        string? FieldOf(JsonObject view, string key, string at, string type) =>
            view[key] is not { } node ? null
            : Json.AsString(node) is { } id && fields.TryGetValue(id, out var field) && field.Type == type ? null
            : $"{at}.{key} must be the id of a {type} field";

        if (data["kanban"] is { } kanbanNode)
        {
            if (kanbanNode is not JsonObject kanban) return "data.kanban must be an object";
            if (Json.UnknownKey(kanban, ["group"]) is { } extra) return $"data.kanban has no field {extra}; it takes group";
            if (FieldOf(kanban, "group", "data.kanban", "select") is { } problem) return problem;
        }
        if (data["timeline"] is { } timelineNode)
        {
            if (timelineNode is not JsonObject timeline) return "data.timeline must be an object";
            string[] keys = ["start", "end", "group", "scale"];
            if (Json.UnknownKey(timeline, keys) is { } extra) return $"data.timeline has no field {extra}; it takes {Json.List(keys)}";
            if ((FieldOf(timeline, "start", "data.timeline", "date") ?? FieldOf(timeline, "end", "data.timeline", "date")
                 ?? FieldOf(timeline, "group", "data.timeline", "select")) is { } problem) return problem;
            if (!Json.AbsentOrOneOf(timeline["scale"], Scales)) return $"data.timeline.scale must be {Json.List(Scales)}";
        }
        if (data["matrix"] is { } matrixNode)
        {
            if (matrixNode is not JsonObject matrix) return "data.matrix must be an object";
            string[] keys = ["x", "y", "max", "labels"];
            if (Json.UnknownKey(matrix, keys) is { } extra) return $"data.matrix has no field {extra}; it takes {Json.List(keys)}";
            if ((FieldOf(matrix, "x", "data.matrix", "number") ?? FieldOf(matrix, "y", "data.matrix", "number")) is { } problem) return problem;
            if (matrix["max"] is { } max && (!Json.IsNumber(max, out var top) || top is <= 0 or > 1_000_000))
                return "data.matrix.max must be a number above 0, up to 1000000";
            if (matrix["labels"] is { } labels
                && (labels is not JsonArray four || four.Count != 4 || four.Any(l => Json.AsString(l) is not { Length: <= MaxNameLength })))
                return $"data.matrix.labels must be a list of 4 names of up to {MaxNameLength} characters";
        }
        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,40}$")]
    private static partial Regex Id();
}
