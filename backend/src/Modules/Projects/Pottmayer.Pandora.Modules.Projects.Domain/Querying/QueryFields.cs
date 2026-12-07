using System.Globalization;
using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>How a field compares, which operators it takes and what its value reads as.</summary>
public enum QueryFieldKind
{
    /// <summary>A string compared ignoring case.</summary>
    Text,
    /// <summary>A tree path such as <c>2026 › Q4 › Sprint 23</c>: text plus <c>under</c>.</summary>
    Path,
    /// <summary>A user id; <c>@me</c> is the caller.</summary>
    User,
    Number,
    /// <summary>A date; <c>@today</c>, <c>@today-7</c>, <c>@today+3</c>.</summary>
    Date,
    Boolean,
    /// <summary>A list of strings (tags, a multi-select's labels): <c>eq</c> / <c>contains</c> mean "has".</summary>
    List,
    /// <summary>Only <c>match</c> (and <c>empty</c>): other items related to this one.</summary>
    Relation,
}

/// <param name="Value">
/// The item's value: string (Text, Path, User), decimal (Number), DateOnly (Date), bool (Boolean),
/// IReadOnlyList&lt;string&gt; (List) or null when empty. Relation fields have none.
/// </param>
public sealed record QueryField(string Id, string Label, QueryFieldKind Kind, Func<QueryRow, object?> Value)
{
    /// <summary>The field's key in the item's history (prj015); null when the history does not record it.</summary>
    public string? HistoryKey { get; init; }

    /// <summary>Takes <c>was-ever</c>: the current value or any past one in the history.</summary>
    public bool WasEver { get; init; }

    /// <summary>Turns a history value (a state's name) into this field's value (its category); null keeps it.</summary>
    public Func<QueryRow, string, string?>? FromHistory { get; init; }

    /// <summary>The related items for <c>match</c>; null when the field takes no <c>match</c>.</summary>
    public Func<QueryRow, IEnumerable<QueryRow>>? Related { get; init; }

    /// <summary>Can be a column and a group.</summary>
    public bool Shown { get; init; } = true;

    /// <summary>Can be in a condition (rank is sort only).</summary>
    public bool Filtered { get; init; } = true;

    public bool Sorted { get; init; } = true;

    /// <summary>Summed in a group (priority is a number but not an amount).</summary>
    public bool Summed => Kind == QueryFieldKind.Number && Id != "priority";
}

/// <summary>
/// The fields a query can name. System fields are fixed; each custom field is <c>custom:{fieldId}</c> with the kind its
/// type gives. A new field is one entry here (areas, releases and links come this way).
/// </summary>
public static class QueryFields
{
    public const string CustomPrefix = "custom:";

    private static readonly IReadOnlyList<QueryField> System =
    [
        new("key", "Key", QueryFieldKind.Text, r => r.Key),
        new("title", "Title", QueryFieldKind.Text, r => r.Item.Title) { HistoryKey = "title" },
        new("type", "Type", QueryFieldKind.Text, r => r.Type?.Name) { HistoryKey = "type" },
        new("state", "State", QueryFieldKind.Text, r => r.State?.Name) { HistoryKey = "state", WasEver = true },
        new("category", "Category", QueryFieldKind.Text, r => r.State?.Category.Value)
        {
            HistoryKey = "state", WasEver = true,
            // The history records state names; a name reads as the category of the item's type's state of that name.
            FromHistory = (r, name) => r.Type?.States.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))?.Category.Value,
        },
        new("reason", "Reason", QueryFieldKind.Text, r => r.Item.Reason) { HistoryKey = "reason" },
        new("assignee", "Assignee", QueryFieldKind.User, r => r.Item.AssigneeId?.ToString()) { HistoryKey = "assignee", WasEver = true },
        new("priority", "Priority", QueryFieldKind.Number, r => (decimal?)r.Item.Priority) { HistoryKey = "priority" },
        new("tags", "Tags", QueryFieldKind.List, r => r.Item.Tags) { HistoryKey = "tags" },
        new("storyPoints", "Story points", QueryFieldKind.Number, r => r.Item.StoryPoints) { HistoryKey = "storyPoints" },
        new("originalWork", "Original work", QueryFieldKind.Number, r => r.Item.OriginalWork) { HistoryKey = "originalWork" },
        new("remainingWork", "Remaining work", QueryFieldKind.Number, r => r.Item.RemainingWork) { HistoryKey = "remainingWork" },
        new("completedWork", "Completed work", QueryFieldKind.Number, r => r.Item.CompletedWork) { HistoryKey = "completedWork" },
        new("startDate", "Start date", QueryFieldKind.Date, r => r.Item.StartDate) { HistoryKey = "startDate" },
        new("dueDate", "Due date", QueryFieldKind.Date, r => r.Item.DueDate) { HistoryKey = "dueDate" },
        new("targetDate", "Target date", QueryFieldKind.Date, r => r.Item.TargetDate) { HistoryKey = "targetDate" },
        new("createdAt", "Created", QueryFieldKind.Date, r => Day(r.Item.CreatedAt)),
        new("changedAt", "Changed", QueryFieldKind.Date, r => Day(r.Item.UpdatedAt ?? r.Item.CreatedAt)),
        new("closedAt", "Closed", QueryFieldKind.Date, r => r.Item.ClosedAt is { } at ? Day(at) : null),
        new("iteration", "Iteration", QueryFieldKind.Path, r => r.IterationPath) { HistoryKey = "iteration", WasEver = true },
        new("parent", "Parent", QueryFieldKind.Text, r => r.Parent?.Key)
        {
            HistoryKey = "parent", Related = r => r.Parent is null ? [] : [r.Parent],
        },
        new("hasChildren", "Has children", QueryFieldKind.Boolean, r => r.Children.Count > 0),
        new("rank", "Rank", QueryFieldKind.Text, r => r.Item.Rank) { Shown = false, Filtered = false },
        new("children", "Children", QueryFieldKind.Relation, _ => null) { Related = r => r.Children, Shown = false, Sorted = false },
    ];

    /// <summary>The system field ids, in their canonical case.</summary>
    public static IReadOnlyList<string> SystemIds { get; } = [.. System.Select(f => f.Id)];

    public static IReadOnlyDictionary<string, QueryField> For(IReadOnlyList<CustomField> customFields)
    {
        var fields = System.ToDictionary(f => f.Id, StringComparer.OrdinalIgnoreCase);
        foreach (var field in customFields)
        {
            var id = CustomPrefix + field.Id;
            fields[id] = Custom(id, field);
        }
        return fields;
    }

    private static QueryField Custom(string id, CustomField field)
    {
        var key = field.Id.ToString();
        var type = field.Type;
        JsonElement? Raw(QueryRow r) =>
            r.Custom.ValueKind == JsonValueKind.Object && r.Custom.TryGetProperty(key, out var v) && v.ValueKind != JsonValueKind.Null ? v : null;

        var (kind, read) = type switch
        {
            _ when type == FieldType.Number || type == FieldType.Decimal =>
                (QueryFieldKind.Number, (Func<QueryRow, object?>)(r => Raw(r) is { ValueKind: JsonValueKind.Number } v ? v.GetDecimal() : null)),
            _ when type == FieldType.Date || type == FieldType.DateTime =>
                (QueryFieldKind.Date, r => Raw(r) is { ValueKind: JsonValueKind.String } v
                    && DateTimeOffset.TryParse(v.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var at)
                        ? DateOnly.FromDateTime(at.DateTime) : null),
            _ when type == FieldType.Boolean => (QueryFieldKind.Boolean, r => Raw(r) is { ValueKind: JsonValueKind.True }),
            _ when type == FieldType.MultiSelect =>
                (QueryFieldKind.List, r => Raw(r) is { ValueKind: JsonValueKind.Array } v
                    ? v.EnumerateArray().Select(o => Label(field, o.GetString()!)).ToList() : Array.Empty<string>()),
            _ when type == FieldType.SingleSelect =>
                (QueryFieldKind.Text, r => Raw(r) is { ValueKind: JsonValueKind.String } v ? Label(field, v.GetString()!) : null),
            _ when type == FieldType.User => (QueryFieldKind.User, r => Raw(r)?.GetString()),
            _ => (QueryFieldKind.Text, r => Raw(r)?.ToString()),
        };
        return new QueryField(id, field.Name, kind, read) { HistoryKey = id };
    }

    /// <summary>An option's label; an option removed since reads as its id.</summary>
    private static string Label(CustomField field, string optionId)
    {
        using var config = JsonDocument.Parse(field.Config);
        if (config.RootElement.ValueKind == JsonValueKind.Object && config.RootElement.TryGetProperty("options", out var options)
            && options.ValueKind == JsonValueKind.Array)
            foreach (var option in options.EnumerateArray())
                if (option.GetProperty("id").GetString() == optionId) return option.GetProperty("label").GetString()!;
        return optionId;
    }

    private static DateOnly Day(DateTimeOffset at) => DateOnly.FromDateTime(at.UtcDateTime);
}
