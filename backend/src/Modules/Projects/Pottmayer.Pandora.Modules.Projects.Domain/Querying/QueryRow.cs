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
    public string? AreaPath { get; init; }
    public string? ReleaseName { get; init; }
    public JsonElement Custom { get; init; }
    public QueryRow? Parent { get; private set; }
    public List<QueryRow> Children { get; } = [];

    /// <summary>The linked items, each with the kind as read from this item (<c>blocks</c> here is <c>blocked-by</c> there); empty unless the query reads links.</summary>
    public List<(string Kind, QueryRow Item)> Links { get; } = [];

    /// <summary>Every recorded change, oldest first; empty unless the query reads the history (<c>was-ever</c>, <c>changed-since</c>).</summary>
    public IReadOnlyList<(DateTimeOffset ChangedAt, FieldChange Change)> History { get; private init; } = [];

    /// <summary>The rows of a project's items, linked to their parent and children.</summary>
    /// <param name="revisions">The project's history, or null when the query does not read it.</param>
    /// <param name="links">The project's links, or null when the query does not read them.</param>
    public static IReadOnlyList<QueryRow> Build(
        string projectKey, IReadOnlyList<WorkItem> items, QueryScope scope, IReadOnlyList<ItemRevision>? revisions = null,
        IReadOnlyList<ItemLink>? links = null)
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
            AreaPath = i.AreaId is { } area ? scope.AreaPaths.GetValueOrDefault(area) : null,
            ReleaseName = i.ReleaseId is { } release ? scope.ReleaseNames.GetValueOrDefault(release) : null,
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
        foreach (var link in links ?? [])
            if (byId.TryGetValue(link.FromItemId, out var from) && byId.TryGetValue(link.ToItemId, out var to))
            {
                // Each side reads the link its own way; related reads the same from both.
                from.Links.Add((link.Kind, to));
                to.Links.Add((link.LabelFor(link.ToItemId).Replace(' ', '-'), from));
            }
        return rows;
    }
}
