using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Documents.Types;

/// <summary>
/// A database table: a <c>name</c>, an optional <c>schema</c> and <c>comment</c>, its <c>columns</c> (each with a stable
/// <c>id</c>, <c>name</c>, <c>type</c>, the flags <c>pk</c>, <c>nn</c>, <c>uk</c>, <c>identity</c> and the texts
/// <c>default</c>, <c>check</c>, <c>comment</c>), and table-level <c>uniques</c>, <c>checks</c> and <c>indexes</c>. A column
/// is a foreign key when a connector's <c>reference</c> names it, never by a flag of its own.
/// </summary>
public sealed partial class DbTableType : IBoardItemType
{
    public const int MaxColumns = 200;
    public const int MaxConstraints = 50;
    public const int MaxNameLength = 100;
    public const int MaxTextLength = 1000;

    private static readonly string[] Keys = ["name", "schema", "comment", "columns", "uniques", "checks", "indexes", "style"];
    private static readonly string[] ColumnKeys = ["id", "name", "type", "pk", "nn", "uk", "identity", "default", "check", "comment"];
    private static readonly StyleField[] Style = [ItemStyle.Fill, ItemStyle.FontSize, ItemStyle.Font];

    public string Name => "dbtable";
    public bool HasBox => true;
    public bool HoldsItems => false;

    /// <summary>The ids of a table's columns, for a reference to check its pairs against.</summary>
    public static HashSet<string> ColumnIds(JsonObject data) =>
        (data["columns"] as JsonArray)?.Select(c => Json.AsString(c?["id"])).OfType<string>().ToHashSet(StringComparer.Ordinal) ?? [];

    public string? Check(BoardItem item, BoardCheck board)
    {
        var data = item.Data;
        if (Json.UnknownKey(data, Keys) is { } extra) return $"data has no field {extra}; it takes {Json.List(Keys)}";
        if (Name_(data["name"], "data.name", required: true) is { } nameProblem) return nameProblem;
        if (Name_(data["schema"], "data.schema", required: false) is { } schemaProblem) return schemaProblem;
        if (Text(data["comment"], "data.comment") is { } commentProblem) return commentProblem;
        if (CheckColumns(data["columns"]) is { } columnProblem) return columnProblem;

        var columns = ColumnIds(data);
        if (CheckList(data["uniques"], "uniques", ["id", "name", "columns"], columns, needsColumns: true) is { } uniqueProblem) return uniqueProblem;
        if (CheckList(data["checks"], "checks", ["id", "name", "expression"], columns, needsColumns: false) is { } checkProblem) return checkProblem;
        if (CheckList(data["indexes"], "indexes", ["id", "name", "columns", "unique"], columns, needsColumns: true) is { } indexProblem) return indexProblem;
        return ItemStyle.Check(data["style"], Style);
    }

    private static string? CheckColumns(JsonNode? node)
    {
        if (node is null) return null;
        if (node is not JsonArray list || list.Count > MaxColumns) return $"data.columns must be a list of at most {MaxColumns} columns";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.columns[{i}]";
            if (list[i] is not JsonObject column) return $"{at} must be an object";
            if (Json.UnknownKey(column, ColumnKeys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(ColumnKeys)}";
            if (Json.AsString(column["id"]) is not { } id || !Id().IsMatch(id)) return $"{at}.id must be 1 to 40 letters, digits, - or _";
            if (!ids.Add(id)) return $"{at}.id {id} is used twice";
            if (Name_(column["name"], $"{at}.name", required: true) is { } nameProblem) return nameProblem;
            if (!names.Add(Json.AsString(column["name"])!)) return $"{at}.name {Json.AsString(column["name"])} is used twice";
            if (Name_(column["type"], $"{at}.type", required: false) is { } typeProblem) return typeProblem;
            foreach (var flag in new[] { "pk", "nn", "uk", "identity" })
                if (column[flag] is { } value && !Json.IsBool(value)) return $"{at}.{flag} must be true or false";
            foreach (var text in new[] { "default", "check", "comment" })
                if (Text(column[text], $"{at}.{text}") is { } problem) return problem;
        }
        return null;
    }

    /// <summary>Unique keys, checks or indexes: objects with an id, an optional name, and columns of this table.</summary>
    private static string? CheckList(JsonNode? node, string field, string[] keys, HashSet<string> columns, bool needsColumns)
    {
        if (node is null) return null;
        if (node is not JsonArray list || list.Count > MaxConstraints) return $"data.{field} must be a list of at most {MaxConstraints}";
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < list.Count; i++)
        {
            var at = $"data.{field}[{i}]";
            if (list[i] is not JsonObject entry) return $"{at} must be an object";
            if (Json.UnknownKey(entry, keys) is { } extra) return $"{at} has no field {extra}; it takes {Json.List(keys)}";
            if (Json.AsString(entry["id"]) is not { } id || !Id().IsMatch(id) || !ids.Add(id)) return $"{at}.id must be a unique id";
            if (Name_(entry["name"], $"{at}.name", required: false) is { } nameProblem) return nameProblem;
            if (entry["unique"] is { } unique && !Json.IsBool(unique)) return $"{at}.unique must be true or false";
            if (keys.Contains("expression") && (Json.AsString(entry["expression"]) is not { Length: > 0 } expression || expression.Length > MaxTextLength))
                return $"{at}.expression must be text of 1 to {MaxTextLength} characters";
            if (!needsColumns) continue;
            if (entry["columns"] is not JsonArray named || named.Count == 0) return $"{at}.columns must name at least one column";
            if (named.FirstOrDefault(c => !columns.Contains(Json.AsString(c) ?? string.Empty)) is { } missing)
                return $"{at}.columns: {missing.ToJsonString()} is not a column of this table";
        }
        return null;
    }

    private static string? Name_(JsonNode? node, string at, bool required)
    {
        if (node is null) return required ? $"{at} is required" : null;
        return Json.AsString(node) is { Length: > 0 and <= MaxNameLength } ? null : $"{at} must be text of 1 to {MaxNameLength} characters";
    }

    private static string? Text(JsonNode? node, string at) =>
        node is null || Json.AsString(node) is { Length: <= MaxTextLength } ? null : $"{at} must be text of at most {MaxTextLength} characters";

    [GeneratedRegex("^[A-Za-z0-9_-]{1,40}$")]
    private static partial Regex Id();
}
