using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class SalaryRepository(IDataContextAccessor accessor)
    : StandardRepository<Salary, Guid>(accessor), ISalaryRepository
{
    public Task<Salary?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<Salary>> ListForUserAsync(Guid userId, Guid? positionId, CancellationToken ct = default) =>
        await Queryable()
            .Where(x => x.UserId == userId && (positionId == null || x.PositionId == positionId))
            .OrderBy(x => x.EffectiveFrom).ToListAsync(ct);
}
