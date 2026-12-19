using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class RuleProfileRepository(IDataContextAccessor accessor)
    : StandardRepository<RuleProfile, Guid>(accessor), IRuleProfileRepository
{
    public Task<RuleProfile?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<RuleProfile>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(x => x.UserId == userId).OrderBy(x => x.Name).ToListAsync(ct);
}
