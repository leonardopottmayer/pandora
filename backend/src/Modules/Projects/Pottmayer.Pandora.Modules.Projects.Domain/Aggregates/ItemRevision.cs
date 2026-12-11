using System.Text.Json;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

/// <summary>One field that changed in a revision, with readable old and new values (a state's name, a parent's key).</summary>
public sealed record FieldChange(string Field, string? Old, string? New);

/// <summary>One revision of an item (prj015): every field that changed, who and when.</summary>
public sealed class ItemRevision : AggregateRoot<Guid>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Guid ItemId { get; private set; }
    public Guid ChangedBy { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }
    public string Changes { get; private set; } = "[]";

    private ItemRevision() { }

    public static ItemRevision Create(Guid itemId, Guid userId, IReadOnlyList<FieldChange> changes, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(), ItemId = itemId, ChangedBy = userId, ChangedAt = timeProvider.GetUtcNow(),
            Changes = JsonSerializer.Serialize(changes, Json),
        };

    public IReadOnlyList<FieldChange> ReadChanges() => JsonSerializer.Deserialize<List<FieldChange>>(Changes, Json) ?? [];
}
