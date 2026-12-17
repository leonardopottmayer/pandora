using Pottmayer.Pandora.Shared.Domain;

namespace Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;

/// <summary>What a user prefers about Finances itself. No row means the defaults.</summary>
public sealed class FinancesPreferences : IAuditable
{
    public Guid UserId { get; private set; }

    /// <summary>Read a queued receipt or invoice with the user's AI provider as soon as it arrives. Off by default.</summary>
    public bool ReadReceiptsWithAi { get; private set; }

    public Guid? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    private FinancesPreferences() { }

    public static FinancesPreferences Create(Guid userId, bool readReceiptsWithAi) =>
        new() { UserId = userId, ReadReceiptsWithAi = readReceiptsWithAi };

    public void Update(bool readReceiptsWithAi) => ReadReceiptsWithAi = readReceiptsWithAi;
}
