using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Core.Ddd;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

/// <summary>
/// A box the user puts transactions in (a trip, a renovation) to see what they add up to (fin030). The
/// <see cref="Name"/> is unique per user. Its transactions are <see cref="CollectionTransaction"/> links,
/// and one transaction can be in several collections.
/// </summary>
public sealed class Collection : AggregateRoot<Guid>, IAuditable
{
    public const int MaxNameLength = 100;

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Color { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private Collection() { }

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= MaxNameLength;

    /// <summary>Builds a collection. Name uniqueness within the user is enforced by the caller before this runs.</summary>
    public static Collection Create(Guid userId, string name, string? color, TimeProvider timeProvider) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Name = name.Trim(),
            Color = color,
            CreatedAt = timeProvider.GetUtcNow()
        };

    /// <summary>Renames and/or recolors the collection. Uniqueness within the user is enforced by the caller.</summary>
    public void Update(string name, string? color)
    {
        Name = name.Trim();
        Color = color;
    }
}
