using System.Globalization;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>
/// Writes a query's filter and sort as the text <see cref="QueryParser"/> reads: parentheses only where precedence
/// needs them, custom fields by name, strings quoted when a bare word would read differently. Formatting the parse of
/// a formatted text gives the same text.
/// </summary>
public static class QueryFormatter
{
    private const int OrLevel = 1;
    private const int AndLevel = 2;
    private const int NotLevel = 3;

    private static readonly HashSet<string> Keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "and", "or", "not", "in", "is", "empty", "was", "ever", "changed", "since", "under", "matches", "between", "order",
        "by", "asc", "desc", "contains", "starts", "with", "category",
    };

    private static readonly Dictionary<string, string> Symbols = new()
    {
        ["eq"] = "=", ["neq"] = "!=", ["lt"] = "<", ["lte"] = "<=", ["gt"] = ">", ["gte"] = ">=",
        ["contains"] = "contains", ["not-contains"] = "not contains", ["starts-with"] = "starts with", ["was-ever"] = "was ever",
        ["changed-since"] = "changed since", ["under"] = "under", ["in"] = "in", ["not-in"] = "not in",
    };

    public static string Format(Query query, IReadOnlyList<CustomField> customFields)
    {
        var filter = query.Filter is null ? string.Empty : Node(query.Filter, 0, customFields);
        if (query.Sort is not { Count: > 0 } sort) return filter;
        var order = "order by " + string.Join(", ", sort.Select(s => Field(s.Field, customFields) + (s.Descending ? " desc" : string.Empty)));
        return filter.Length == 0 ? order : $"{filter} {order}";
    }

    /// <summary>One node as text, for error messages too: never fails, whatever the values.</summary>
    public static string Format(QueryNode node, IReadOnlyList<CustomField> customFields) => Node(node, 0, customFields);

    private static string Node(QueryNode node, int parentLevel, IReadOnlyList<CustomField> fields) => node switch
    {
        AndNode and => Group(and.Nodes, " and ", AndLevel, parentLevel, fields),
        OrNode or => Group(or.Nodes, " or ", OrLevel, parentLevel, fields),
        NotNode not => Node(not.Node, NotLevel, fields) is { Length: > 0 } inner ? "not " + inner : string.Empty,
        ConditionNode condition => Condition(condition, fields),
        _ => string.Empty,
    };

    private static string Group(IReadOnlyList<QueryNode> nodes, string separator, int level, int parentLevel, IReadOnlyList<CustomField> fields)
    {
        var parts = nodes.Select(n => Node(n, level, fields)).Where(p => p.Length > 0).ToList();
        // A group of one is its child: it takes the parent's place, so it is wrapped as the child would be.
        if (parts.Count == 1) return Node(nodes.First(n => Node(n, level, fields).Length > 0), parentLevel, fields);
        var text = string.Join(separator, parts);
        return parts.Count > 1 && level < parentLevel ? $"({text})" : text;
    }

    private static string Condition(ConditionNode c, IReadOnlyList<CustomField> fields)
    {
        var op = c.Op?.ToLowerInvariant() ?? string.Empty;
        if (string.Equals(c.Field, "category", StringComparison.OrdinalIgnoreCase) && op is "eq" or "in")
            return $"state in category {(op == "in" ? List(c.Value) : Value(c.Value))}";

        var field = Field(c.Field, fields);
        c = OptionLabels(c, fields);
        return op switch
        {
            "empty" => $"{field} is empty",
            "not-empty" => $"{field} is not empty",
            "in" or "not-in" => $"{field} {Symbols[op]} {List(c.Value)}",
            "between" when c.Value is IReadOnlyList<object?> { Count: 2 } range => $"{field} between {Value(range[0])} and {Value(range[1])}",
            "match" when c.Value is QueryNode inner => $"{field} matches ({Node(inner, 0, fields)})",
            _ when Symbols.TryGetValue(op, out var symbol) => $"{field} {symbol} {Value(c.Value)}",
            _ => $"{field} {op} {Value(c.Value)}".TrimEnd(),
        };
    }

    /// <summary>A select field's option ids as their labels, so the text reads as the screen does.</summary>
    private static ConditionNode OptionLabels(ConditionNode c, IReadOnlyList<CustomField> fields)
    {
        if (fields.FirstOrDefault(f => string.Equals(QueryFields.CustomPrefix + f.Id, c.Field, StringComparison.OrdinalIgnoreCase)) is not { } field
            || QueryFields.Options(field).Count == 0)
            return c;
        object? Label(object? value) => value is string id ? QueryFields.Label(field, id) : value;
        return c with { Value = c.Value is IEnumerable<object?> list ? list.Select(Label).ToList() : Label(c.Value) };
    }

    private static string Field(string id, IReadOnlyList<CustomField> fields)
    {
        if (id.StartsWith(QueryFields.CustomPrefix, StringComparison.OrdinalIgnoreCase)
            && fields.FirstOrDefault(f => string.Equals(QueryFields.CustomPrefix + f.Id, id, StringComparison.OrdinalIgnoreCase)) is { } custom)
        {
            // A name that reads as a system field or a keyword is quoted, so it stays the custom field.
            var name = custom.Name;
            return IsBare(name) && !QueryFields.SystemIds.Contains(name, StringComparer.OrdinalIgnoreCase) && !name.Contains(':')
                ? name : Quote(name);
        }
        return IsBare(id) ? id : Quote(id);
    }

    private static string List(object? value) =>
        value is IEnumerable<object?> list ? $"({string.Join(", ", list.Select(Value))})" : $"({Value(value)})";

    private static string Value(object? value) => value switch
    {
        null => "\"\"",
        decimal d => d.ToString("0.############", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        string s => IsBare(s) && !QueryParser.NumberPattern().IsMatch(s) ? s : Quote(s),
        IEnumerable<object?> list => List(list),
        QueryNode node => $"({Node(node, 0, [])})",
        _ => Quote(Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty),
    };

    private static bool IsBare(string text) => text.Length > 0 && text.All(QueryParser.IsWordChar) && !Keywords.Contains(text);

    private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
}
