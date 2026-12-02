using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Finances.Persistence.Repositories;

public sealed class BudgetRepository(IDataContextAccessor accessor)
    : StandardRepository<Budget, Guid>(accessor), IBudgetRepository
{
    public async Task<IReadOnlyList<Budget>> GetStartedAsync(Guid userId, string currency, DateOnly until, CancellationToken ct = default)
        => await Queryable().Where(b => b.UserId == userId && b.Currency == currency && b.StartsOn <= until).ToListAsync(ct);

    public Task<Budget?> FindAsync(Guid userId, Guid categoryId, string currency, DateOnly startsOn, CancellationToken ct = default)
        => Queryable().FirstOrDefaultAsync(b => b.UserId == userId && b.CategoryId == categoryId && b.Currency == currency && b.StartsOn == startsOn, ct);
}
