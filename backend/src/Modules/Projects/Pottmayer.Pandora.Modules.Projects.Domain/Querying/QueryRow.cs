using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>An item as a query sees it: the item with what its fields read from (type, state, path, relations, history).</summary>
public sealed class QueryRow
{
    public required WorkItem Item { get; init; }
    public required string Key { get; init; }
    public ItemType? Type { get; init; }
    public WorkflowState? State { get; init; }
    public string? IterationPath { get; init; }
    public JsonElement Custom { get; init; }
    public QueryRow? Parent { get; private set; }
    public List<QueryRow> Children { get; } = [];

    /// <summary>Every recorded change, oldest first; empty unless the query reads the history (<c>was-ever</c>, <c>changed-since</c>).</summary>
    public IReadOnlyList<(DateTimeOffset ChangedAt, FieldChange Change)> History { get; private init; } = [];

    /// <summary>The rows of a project's items, linked to their parent and children.</summary>
    /// <param name="revisions">The project's history, or null when the query does not read it.</param>
    public static IReadOnlyList<QueryRow> Build(
        string projectKey, IReadOnlyList<WorkItem> items, QueryScope scope, IReadOnlyList<ItemRevision>? revisions = null)
    {
        var states = scope.Types.SelectMany(t => t.States.Select(s => (Type: t, State: s))).ToDictionary(x => x.State.Id);
        var history = (revisions ?? []).ToLookup(r => r.ItemId);
        var rows = items.Select(i => new QueryRow
        {
            Item = i,
            Key = $"{projectKey}-{i.Number}",
            Type = scope.Types.FirstOrDefault(t => t.Id == i.ItemTypeId),
            State = states.TryGetValue(i.StateId, out var s) ? s.State : null,
            IterationPath = i.IterationId is { } id ? scope.IterationPaths.GetValueOrDefault(id) : null,
            Custom = JsonSerializer.Deserialize<JsonElement>(i.Custom),
            History = [.. history[i.Id].OrderBy(r => r.ChangedAt).SelectMany(r => r.ReadChanges().Select(c => (r.ChangedAt, c)))],
        }).ToList();

        var byId = rows.ToDictionary(r => r.Item.Id);
        foreach (var row in rows)
            if (row.Item.ParentId is { } parentId && byId.TryGetValue(parentId, out var parent))
            {
                row.Parent = parent;
                parent.Children.Add(row);
            }
        return rows;
    }
}
