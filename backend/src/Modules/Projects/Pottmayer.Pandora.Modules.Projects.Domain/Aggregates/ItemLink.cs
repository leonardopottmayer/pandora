using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>
/// A link between two items of a project (prj013). Directed kinds read from the source: A <c>blocks</c> B, A
/// <c>duplicates</c> B, A is the <c>predecessor</c> of B; <c>related</c> has no direction and is stored once.
/// </summary>
public sealed class ItemLink
{
    public const string Related = "related";
    public const string Blocks = "blocks";
    public const string Duplicates = "duplicates";
    public const string Predecessor = "predecessor";

    public static readonly IReadOnlyList<string> Kinds = [Related, Blocks, Duplicates, Predecessor];

    /// <summary>How a kind reads from the target's side.</summary>
    private static readonly Dictionary<string, string> Inverse = new()
    {
        [Related] = Related,
        [Blocks] = "blocked-by",
        [Duplicates] = "duplicated-by",
        [Predecessor] = "successor",
    };

    public Guid FromItemId { get; private set; }
    public Guid ToItemId { get; private set; }
    public string Kind { get; private set; } = string.Empty;
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private ItemLink() { }

    public static Result<ItemLink> Create(Guid fromItemId, Guid toItemId, string kind, Guid userId, TimeProvider timeProvider)
    {
        if (!Kinds.Contains(kind)) return Result<ItemLink>.Failure([LinkErrors.InvalidKind]);
        if (fromItemId == toItemId) return Result<ItemLink>.Failure([LinkErrors.Self]);
        return Result<ItemLink>.Success(new ItemLink
        {
            FromItemId = fromItemId, ToItemId = toItemId, Kind = kind, CreatedBy = userId, CreatedAt = timeProvider.GetUtcNow(),
        });
    }

    /// <summary>
    /// The stored kind and direction of a kind as read from one item: <c>blocked-by</c> is a <c>blocks</c> link from
    /// the other item. Null for an unknown kind.
    /// </summary>
    public static (string Kind, bool Outgoing)? Parse(string? kind) =>
        kind is null ? null
        : Kinds.Contains(kind) ? (kind, true)
        : Inverse.FirstOrDefault(p => p.Value == kind && p.Key != Related) is { Key: { } stored } ? (stored, false)
        : null;

    /// <summary>The label from <paramref name="itemId"/>'s side, such as <c>blocks</c> or <c>blocked by</c>.</summary>
    public string LabelFor(Guid itemId) => (itemId == FromItemId ? Kind : Inverse[Kind]).Replace('-', ' ');

    /// <summary>The other end of the link, seen from <paramref name="itemId"/>.</summary>
    public Guid OtherThan(Guid itemId) => itemId == FromItemId ? ToItemId : FromItemId;

    /// <summary>Whether this link already joins the pair the same way; <c>related</c> joins them both ways.</summary>
    public bool Joins(Guid fromItemId, Guid toItemId, string kind) =>
        Kind == kind && ((FromItemId == fromItemId && ToItemId == toItemId)
                         || (kind == Related && FromItemId == toItemId && ToItemId == fromItemId));
}
