using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Querying;

/// <summary>A query over a project's items (spec §8.3): the filter tree, the sort, the columns, group by and mode.</summary>
/// <param name="Filter">Null matches every item.</param>
/// <param name="Sort">Null or empty sorts by rank.</param>
/// <param name="Columns">Null or empty shows key, title, type, state and assignee.</param>
/// <param name="Mode"><c>flat</c> (default) or <c>tree</c>: the matches plus their ancestors.</param>
public sealed record Query(
    QueryNode? Filter = null, IReadOnlyList<QuerySort>? Sort = null, IReadOnlyList<string>? Columns = null,
    string? GroupBy = null, string? Mode = null)
{
    public const string Flat = "flat";
    public const string Tree = "tree";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    public string ToJson() => JsonSerializer.Serialize(this, Json);

    public static Query FromJson(string json) => JsonSerializer.Deserialize<Query>(json, Json)!;
}

/// <param name="Dir"><c>asc</c> (default) or <c>desc</c>.</param>
public sealed record QuerySort(string Field, string? Dir = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Descending => string.Equals(Dir, "desc", StringComparison.OrdinalIgnoreCase);
}
