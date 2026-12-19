using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class PositionRepository(IDataContextAccessor accessor)
    : StandardRepository<Position, Guid>(accessor), IPositionRepository
{
    public Task<Position?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public async Task<IReadOnlyList<Position>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(x => x.UserId == userId).OrderByDescending(x => x.StartDate).ThenBy(x => x.Title).ToListAsync(ct);

    public Task<bool> AnyForCompanyAsync(Guid companyId, CancellationToken ct = default) =>
        Queryable().AnyAsync(x => x.CompanyId == companyId, ct);
}
