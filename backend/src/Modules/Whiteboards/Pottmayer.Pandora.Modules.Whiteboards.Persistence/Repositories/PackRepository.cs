using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class PackRepository(IDataContextAccessor accessor) : StandardRepository<Pack, Guid>(accessor), IPackRepository
{
    private IQueryable<PackItem> Items => DbContext.Set<PackItem>();

    public Task<Pack?> FindWithItemsAsync(Guid id, CancellationToken ct = default) =>
        Set.Include(p => p.Items).FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<Pack?> FindByKeyAsync(string key, Guid userId, CancellationToken ct = default) =>
        Set.AsNoTracking()
            .Where(p => p.Key == key && (p.OwnerUserId == userId || p.OwnerUserId == null))
            // The user's own pack wins over a system one (false sorts first).
            .OrderBy(p => p.OwnerUserId == null)
            .FirstOrDefaultAsync(ct);

    public Task<bool> KeyTakenAsync(string key, Guid userId, CancellationToken ct = default) =>
        Set.AnyAsync(p => p.Key == key && (p.OwnerUserId == null || p.OwnerUserId == userId), ct);

    public async Task<IReadOnlyList<Pack>> ListUsableAsync(Guid userId, DateTimeOffset now, CancellationToken ct = default)
    {
        var grants = DbContext.Set<PackGrant>().Where(g => g.UserId == userId && (g.ExpiresAt == null || g.ExpiresAt > now));
        return await Set.AsNoTracking()
            .Where(p => p.Status == PackStatus.Active && (
                p.OwnerUserId == userId ||
                (p.OwnerUserId == null && (p.Access == PackAccess.Free || grants.Any(g => g.PackId == p.Id)))))
            .OrderBy(p => p.OwnerUserId != null).ThenBy(p => p.Name)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Pack>> ListSystemAsync(CancellationToken ct = default) =>
        await Set.AsNoTracking().Where(p => p.OwnerUserId == null).ToListAsync(ct);

    public Task<PackItem?> FindItemAsync(Guid packId, PackItemKind kind, string key, CancellationToken ct = default) =>
        Items.AsNoTracking().FirstOrDefaultAsync(i => i.PackId == packId && i.Kind == kind && i.Key == key, ct);

    public async Task<IReadOnlyList<PackItemSummary>> ListItemsAsync(Guid packId, PackItemKind? kind = null, CancellationToken ct = default) =>
        await Items.AsNoTracking()
            .Where(i => i.PackId == packId && (kind == null || i.Kind == kind))
            .OrderBy(i => i.Position).ThenBy(i => i.Name)
            .Select(i => new PackItemSummary(i.Kind, i.Key, i.Name, i.Tags, i.Position, i.Data, i.Category))
            .ToListAsync(ct);
}
