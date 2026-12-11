using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Whiteboards.Persistence.Repositories;

public sealed class UserTemplateRepository(IDataContextAccessor accessor)
    : StandardRepository<UserTemplate, Guid>(accessor), IUserTemplateRepository
{
    public Task<UserTemplate?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId, ct);

    public async Task<IReadOnlyList<UserTemplate>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Set.AsNoTracking()
            .Where(t => t.UserId == userId)
            .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .ToListAsync(ct);
}
