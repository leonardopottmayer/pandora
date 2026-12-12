using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;

public interface IPackRepository : IStandardRepository<Pack, Guid>
{
    /// <summary>A pack with all its items, for a sync or an upload's replacement.</summary>
    Task<Pack?> FindWithItemsAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// The pack <paramref name="userId"/> means by <paramref name="key"/>: their own pack with that key, else the system
    /// pack. No items; access is not checked.
    /// </summary>
    Task<Pack?> FindByKeyAsync(string key, Guid userId, CancellationToken ct = default);

    /// <summary>Whether a system pack or one of the user's packs already has the key.</summary>
    Task<bool> KeyTakenAsync(string key, Guid userId, CancellationToken ct = default);

    /// <summary>
    /// The packs the user may add items from at <paramref name="now"/>: active system packs that are free or that
    /// they hold an active grant for, and their own packs. No items.
    /// </summary>
    Task<IReadOnlyList<Pack>> ListUsableAsync(Guid userId, DateTimeOffset now, CancellationToken ct = default);

    /// <summary>The system packs with their revisions, for the startup sync. No items.</summary>
    Task<IReadOnlyList<Pack>> ListSystemAsync(CancellationToken ct = default);

    Task<PackItem?> FindItemAsync(Guid packId, PackItemKind kind, string key, CancellationToken ct = default);

    /// <summary>A pack's items in their order: of one kind, or of every kind when <paramref name="kind"/> is null.</summary>
    Task<IReadOnlyList<PackItemSummary>> ListItemsAsync(Guid packId, PackItemKind? kind = null, CancellationToken ct = default);
}

/// <summary>A pack item as the panel lists it; <see cref="Data"/> is its small catalog JSON (a shape's size, a logo's color).</summary>
public sealed record PackItemSummary(PackItemKind Kind, string Key, string Name, string[] Tags, int Position, string Data, string? Category = null);
