using Microsoft.EntityFrameworkCore;
using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;
using Pottmayer.Tars.Data.Relational.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Persistence.Repositories;

public sealed class UploadLinkRepository(IDataContextAccessor accessor)
    : StandardRepository<UploadLink, Guid>(accessor), IUploadLinkRepository
{
    public Task<UploadLink?> FindByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        Set.FirstOrDefaultAsync(l => l.TokenHash == tokenHash, ct);
}
