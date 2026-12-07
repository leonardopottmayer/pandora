using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>What a query is read against besides the items: the caller, today, the project's process and fields.</summary>
public sealed class QueryScope
{
    /// <summary>Between the names of a tree path; the same as the iteration and area editors write.</summary>
    public const string PathSeparator = " › ";

    public Guid UserId { get; }
    public DateOnly Today { get; }
    public IReadOnlyList<ItemType> Types { get; }
    public IReadOnlyList<CustomField> CustomFields { get; }

    /// <summary>Each iteration's path, such as <c>2026 › Q4 › Sprint 23</c>.</summary>
    public IReadOnlyDictionary<Guid, string> IterationPaths { get; }

    /// <summary>Each area's path, such as <c>Backend › Identity</c>.</summary>
    public IReadOnlyDictionary<Guid, string> AreaPaths { get; }

    public IReadOnlyDictionary<Guid, string> ReleaseNames { get; }

    /// <summary>The active sprint containing today, else the first active one, else null (<c>@current-sprint</c> matches nothing).</summary>
    public Iteration? CurrentSprint { get; }

    /// <summary>The project's key now, and the keys it had before (ADR 0008): an old item key in a query means the item.</summary>
    public string ProjectKey { get; init; } = string.Empty;
    public IReadOnlySet<string> PreviousKeys { get; init; } = new HashSet<string>();

    /// <summary>The fields a query can name, by id (ignoring case).</summary>
    public IReadOnlyDictionary<string, QueryField> Fields { get; }

    public QueryScope(
        Guid userId, DateOnly today, IReadOnlyList<ItemType> types, IReadOnlyList<Iteration> iterations, IReadOnlyList<CustomField> customFields,
        IReadOnlyList<Area>? areas = null, IReadOnlyList<Release>? releases = null)
    {
        UserId = userId;
        Today = today;
        Types = types;
        CustomFields = customFields;
        IterationPaths = iterations.ToDictionary(i => i.Id, i => PathOf(iterations, i));
        AreaPaths = (areas ?? []).ToDictionary(a => a.Id, a => PathOf(areas!, a));
        ReleaseNames = (releases ?? []).ToDictionary(r => r.Id, r => r.Name);
        var active = iterations.Where(i => i.IsSprint && i.State == Iteration.Active).OrderBy(i => i.StartDate).ToList();
        CurrentSprint = active.FirstOrDefault(i => i.StartDate <= today && today <= i.EndDate) ?? active.FirstOrDefault();
        Fields = QueryFields.For(customFields);
    }

    private static string PathOf<T>(IReadOnlyList<T> all, T node) where T : class, ITreeNode
    {
        var names = new List<string>();
        for (var current = node; current is not null; current = all.FirstOrDefault(i => i.Id == current.ParentId))
            names.Insert(0, current.Name);
        return string.Join(QueryScope.PathSeparator, names);
    }
}
