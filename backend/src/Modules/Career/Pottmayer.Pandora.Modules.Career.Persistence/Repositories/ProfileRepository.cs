using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Career.Persistence.Repositories;

public sealed class ProfileRepository(IDataContextAccessor accessor)
    : StandardRepository<Profile, Guid>(accessor), IProfileRepository
{
    public Task<Profile?> FindForUserAsync(Guid userId, CancellationToken ct = default) =>
        Queryable().FirstOrDefaultAsync(x => x.UserId == userId, ct);
}
