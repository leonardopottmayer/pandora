using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class TechnologyRepository(IDataContextAccessor accessor)
    : StandardRepository<Technology, Guid>(accessor), ITechnologyRepository
{
    public Task<Technology?> FindForUserAsync(Guid id, Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);

    public Task<Technology?> FindByNameAsync(Guid userId, string name, CancellationToken ct = default)
    {
        var lower = name.Trim().ToLower();
        return Queryable().FirstOrDefaultAsync(x => x.UserId == userId && x.Name.ToLower() == lower, ct);
    }

    public async Task<IReadOnlyList<Technology>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Queryable().Where(x => x.UserId == userId).OrderBy(x => x.Name).ToListAsync(ct);
}
