using System.Globalization;
using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>A checked query: the filter as a predicate over rows, and the fields of its columns, sort and grouping.</summary>
/// <param name="NeedsHistory">The filter reads the history, so the rows must carry it.</param>
/// <param name="NeedsLinks">The filter reads links (<c>linked:*</c>), so the rows must carry them.</param>
public sealed record CompiledQuery(
    Func<QueryRow, bool> Matches, bool NeedsHistory, IReadOnlyList<QueryField> Columns,
    IReadOnlyList<(QueryField Field, bool Descending)> Sort, QueryField? GroupBy, bool Tree, bool NeedsLinks = false);

/// <summary>
/// Checks a query against a project's fields and turns it into a predicate: an unknown field, an operator the field
/// does not take or a bad value is <see cref="QueryErrors.Invalid"/>, naming the condition; too many conditions or
/// levels is <see cref="QueryErrors.TooComplex"/>. Macros (@me, @today±n, @current-sprint) resolve here.
/// </summary>
public sealed partial class QueryCompiler
{
    public const int MaxDepth = 10;
    public const int MaxConditions = 100;

    public static readonly IReadOnlyList<string> DefaultColumns = ["key", "title", "type", "state", "assignee"];

    private static readonly string[] TextOps = ["eq", "neq", "in", "not-in", "contains", "not-contains", "starts-with"];
    private static readonly string[] RangeOps = ["eq", "neq", "in", "not-in", "lt", "lte", "gt", "gte", "between"];

    private static readonly Dictionary<QueryFieldKind, string[]> Operators = new()
    {
        [QueryFieldKind.Text] = TextOps,
        [QueryFieldKind.Path] = [.. TextOps, "under"],
        [QueryFieldKind.User] = ["eq", "neq", "in", "not-in"],
        [QueryFieldKind.Number] = RangeOps,
        [QueryFieldKind.Date] = RangeOps,
        [QueryFieldKind.Boolean] = ["eq", "neq"],
        [QueryFieldKind.List] = TextOps,
        [QueryFieldKind.Relation] = [],
    };

    private static readonly HashSet<string> AllOperators =
        [.. RangeOps, .. TextOps, "under", "empty", "not-empty", "was-ever", "changed-since", "match"];

    /// <summary>Thrown inside the compiler only; <see cref="Compile"/> returns its error.</summary>
    private sealed class QueryException(Error error) : Exception(error.Message)
    {
        public Error Error { get; } = error;
    }

    private readonly QueryScope _scope;
    private int _conditions;
    private bool _history;
    private bool _links;

    private QueryCompiler(QueryScope scope) => _scope = scope;

    public static Result<CompiledQuery> Compile(Query query, QueryScope scope)
    {
        var compiler = new QueryCompiler(scope);
        try
        {
            Func<QueryRow, bool> matches = query.Filter is null ? _ => true : compiler.Node(query.Filter, 1);
            var columns = (query.Columns is { Count: > 0 } c ? c : DefaultColumns).Select(id => compiler.Shown(id, "column")).DistinctBy(f => f.Id).ToList();
            var sort = (query.Sort ?? []).Select(s => compiler.SortBy(s)).ToList();
            var groupBy = string.IsNullOrWhiteSpace(query.GroupBy) ? null : compiler.Shown(query.GroupBy, "group by");
            var mode = query.Mode?.Trim().ToLowerInvariant();
            if (mode is not (null or "" or Query.Flat or Query.Tree)) throw new QueryException(QueryErrors.Invalid($"mode {query.Mode}", "the mode is flat or tree"));
            return Result<CompiledQuery>.Success(new CompiledQuery(matches, compiler._history, columns, sort, groupBy, mode == Query.Tree, compiler._links));
        }
        catch (QueryException e)
        {
            return Result<CompiledQuery>.Failure([e.Error]);
        }
    }

    private QueryField Shown(string id, string what) =>
        _scope.Fields.TryGetValue(id.Trim(), out var field) && field.Shown
            ? field
            : throw new QueryException(QueryErrors.Invalid($"{what} {id}", "unknown field, or one that cannot be shown"));

    private (QueryField, bool) SortBy(QuerySort sort)
    {
        if (!_scope.Fields.TryGetValue(sort.Field?.Trim() ?? string.Empty, out var field) || !field.Sorted)
            throw new QueryException(QueryErrors.Invalid($"order by {sort.Field}", "unknown field, or one that cannot sort"));
        if (sort.Dir is { } dir && !string.Equals(dir, "asc", StringComparison.OrdinalIgnoreCase) && !sort.Descending)
            throw new QueryException(QueryErrors.Invalid($"order by {sort.Field} {dir}", "the direction is asc or desc"));
        return (field, sort.Descending);
    }

    private Func<QueryRow, bool> Node(QueryNode node, int depth)
    {
        if (depth > MaxDepth) throw new QueryException(QueryErrors.TooComplex);
        switch (node)
        {
            case AndNode and:
                var all = and.Nodes.Select(n => Node(n, depth + 1)).ToList();
                return r => all.All(m => m(r));
            case OrNode or:
                var any = or.Nodes.Select(n => Node(n, depth + 1)).ToList();
                return r => any.Count == 0 || any.Any(m => m(r));
            case NotNode not:
                var inner = Node(not.Node, depth + 1);
                return r => !inner(r);
            case ConditionNode condition:
                return Condition(condition, depth);
            default:
                throw new QueryException(QueryErrors.TooComplex);
        }
    }

    private Func<QueryRow, bool> Condition(ConditionNode c, int depth)
    {
        if (++_conditions > MaxConditions) throw new QueryException(QueryErrors.TooComplex);
        if (!_scope.Fields.TryGetValue(c.Field?.Trim() ?? string.Empty, out var f) || !f.Filtered) throw Invalid(c, $"there is no field {c.Field}");
        var op = c.Op?.Trim().ToLowerInvariant() ?? string.Empty;
        _links |= f.ReadsLinks;
        if (!AllOperators.Contains(op)) throw Invalid(c, $"there is no operator {c.Op}");

        switch (op)
        {
            case "match":
                if (f.Related is not { } related) throw Invalid(c, $"{f.Id} takes no match");
                if (c.Value is not QueryNode node) throw Invalid(c, "match takes a condition");
                var matches = Node(node, depth + 1);
                return r => related(r).Any(matches);
            case "empty":
                return r => IsEmpty(f, r);
            case "not-empty":
                return r => !IsEmpty(f, r);
            case "was-ever":
                return WasEver(c, f);
            case "changed-since":
                if (f.HistoryKey is not { } key) throw Invalid(c, $"the history does not record {f.Id}");
                var since = (DateOnly)Coerce(c, QueryFieldKind.Date, Single(c))!;
                _history = true;
                return r => r.History.Any(h => h.Change.Field == key && DateOnly.FromDateTime(h.ChangedAt.UtcDateTime) >= since);
        }

        if (!Operators[f.Kind].Contains(op)) throw Invalid(c, $"{f.Id} does not take {op}");
        if (op is "in" or "not-in")
        {
            if (c.Value is not IEnumerable<object?> list || c.Value is string) throw Invalid(c, $"{op} takes a list of values");
            var targets = list.Select(v => CoerceFor(c, f, v)).ToList();
            if (targets.Count == 0) throw Invalid(c, $"{op} takes a list of values");
            return op == "in"
                ? r => targets.Any(t => Equal(f.Kind, f.Value(r), t))
                : r => !targets.Any(t => Equal(f.Kind, f.Value(r), t));
        }
        if (op == "between")
        {
            if (c.Value is not IReadOnlyList<object?> { Count: 2 } range) throw Invalid(c, "between takes two values");
            var (from, to) = (CoerceFor(c, f, range[0])!, CoerceFor(c, f, range[1])!);
            return r => f.Value(r) is { } v && Compare(v, from) >= 0 && Compare(v, to) <= 0;
        }

        var target = CoerceFor(c, f, Single(c));
        return op switch
        {
            "eq" => r => Equal(f.Kind, f.Value(r), target),
            "neq" => r => !Equal(f.Kind, f.Value(r), target),
            "contains" => r => Contains(f.Value(r), (string?)target),
            "not-contains" => r => !Contains(f.Value(r), (string?)target),
            "starts-with" => r => StartsWith(f.Value(r), (string?)target),
            "under" => r => f.Value(r) is string path && target is string t
                            && (Same(path, t) || path.StartsWith(t + QueryScope.PathSeparator, StringComparison.OrdinalIgnoreCase)),
            "lt" => r => f.Value(r) is { } v && Compare(v, target!) < 0,
            "lte" => r => f.Value(r) is { } v && Compare(v, target!) <= 0,
            "gt" => r => f.Value(r) is { } v && Compare(v, target!) > 0,
            _ => r => f.Value(r) is { } v && Compare(v, target!) >= 0,
        };
    }

    /// <summary>The current value, or any old or new value of the field in the history, equals the target.</summary>
    private Func<QueryRow, bool> WasEver(ConditionNode c, QueryField f)
    {
        if (!f.WasEver || f.HistoryKey is not { } key) throw Invalid(c, $"{f.Id} does not take was-ever");
        var target = (string?)CoerceFor(c, f, Single(c));
        _history = true;
        return r => Equal(f.Kind, f.Value(r), target)
                     || r.History.Where(h => h.Change.Field == key)
                                 .SelectMany(h => new[] { h.Change.Old, h.Change.New })
                                 .Any(v => v is not null && Equal(f.Kind, f.FromHistory is null ? v : f.FromHistory(r, v), target));
    }

    private static bool IsEmpty(QueryField f, QueryRow r) =>
        f.Related is { } related && f.Kind == QueryFieldKind.Relation
            ? !related(r).Any()
            : f.Value(r) switch
            {
                null => true,
                string s => s.Length == 0,
                IReadOnlyCollection<string> list => list.Count == 0,
                _ => false,
            };

    private static bool Equal(QueryFieldKind kind, object? value, object? target) => (value, target) switch
    {
        (_, null) => false,
        (IEnumerable<string> list, string t) => list.Any(x => Same(x, t)),
        (null, bool t) => !t,
        (null, _) => false,
        (string v, string t) => Same(v, t),
        _ => Compare(value, target) == 0,
    };

    private static bool Contains(object? value, string? target) => target is not null && value switch
    {
        string s => s.Contains(target, StringComparison.OrdinalIgnoreCase),
        IEnumerable<string> list => list.Any(x => Same(x, target)),
        _ => false,
    };

    private static bool StartsWith(object? value, string? target) => target is not null && value switch
    {
        string s => s.StartsWith(target, StringComparison.OrdinalIgnoreCase),
        IEnumerable<string> list => list.Any(x => x.StartsWith(target, StringComparison.OrdinalIgnoreCase)),
        _ => false,
    };

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>Orders two values of one kind; a value of another kind (a corrupt stored value) sorts as equal.</summary>
    public static int Compare(object a, object b) => (a, b) switch
    {
        (decimal x, decimal y) => x.CompareTo(y),
        (DateOnly x, DateOnly y) => x.CompareTo(y),
        (bool x, bool y) => x.CompareTo(y),
        (string x, string y) => string.Compare(x, y, StringComparison.OrdinalIgnoreCase),
        (IEnumerable<string> x, IEnumerable<string> y) => string.Compare(string.Join(", ", x), string.Join(", ", y), StringComparison.OrdinalIgnoreCase),
        _ => 0,
    };

    private object? Single(ConditionNode c) =>
        c.Value is null or QueryNode || (c.Value is IEnumerable<object?> && c.Value is not string)
            ? throw Invalid(c, $"{c.Op} takes one value")
            : c.Value;

    /// <summary>The condition's value as the field's kind, macros resolved; null only for @current-sprint without a sprint.</summary>
    private object? Coerce(ConditionNode c, QueryFieldKind kind, object? value)
    {
        var text = value switch
        {
            string s => s.Trim(),
            decimal d => d.ToString(CultureInfo.InvariantCulture),
            bool b => b ? "true" : "false",
            _ => throw Invalid(c, "the value is missing"),
        };
        switch (kind)
        {
            case QueryFieldKind.Number:
                return value is decimal number ? number
                    : decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) ? parsed
                    : throw Invalid(c, "the value is a number");
            case QueryFieldKind.Date:
                if (TodayPattern().Match(text) is { Success: true } today)
                    return _scope.Today.AddDays(today.Groups[1].Success ? int.Parse(today.Groups[1].Value, CultureInfo.InvariantCulture) : 0);
                return DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                    ? date
                    : throw Invalid(c, "the value is a date (yyyy-MM-dd) or @today, @today-7, @today+3");
            case QueryFieldKind.Boolean:
                return bool.TryParse(text, out var flag) ? flag : throw Invalid(c, "the value is true or false");
            case QueryFieldKind.User:
                if (Same(text, "@me")) return _scope.UserId.ToString();
                return Guid.TryParse(text, out var user) ? user.ToString() : throw Invalid(c, "the value is a user id or @me");
            case QueryFieldKind.Path:
                if (Same(text, "@current-sprint"))
                    return _scope.CurrentSprint is { } sprint ? _scope.IterationPaths[sprint.Id] : null;
                return string.Join(QueryScope.PathSeparator, text.Split('›').Select(part => part.Trim()));
            default:
                return text;
        }
    }

    /// <summary>The value as the field's kind; a select's label or id becomes the option id.</summary>
    private object? CoerceFor(ConditionNode c, QueryField f, object? value)
    {
        var coerced = Coerce(c, f.Kind, value);
        // An item key written with a key the project had before a rename reads as today's key.
        if (f.Id is "key" or "parent" && coerced is string written && ItemKey.TryParse(written) is { } old && _scope.PreviousKeys.Contains(old.ProjectKey))
            return $"{_scope.ProjectKey}-{old.Number}";
        if (f.Option is not { } option || coerced is not string text) return coerced;
        return option(text) ?? throw Invalid(c, $"{f.Label} has no option {text}");
    }

    private QueryException Invalid(ConditionNode c, string reason) =>
        new(QueryErrors.Invalid(QueryFormatter.Format(c, _scope.CustomFields), reason));

    [GeneratedRegex(@"^@today([+-]\d{1,4})?$", RegexOptions.IgnoreCase)]
    private static partial Regex TodayPattern();
}
