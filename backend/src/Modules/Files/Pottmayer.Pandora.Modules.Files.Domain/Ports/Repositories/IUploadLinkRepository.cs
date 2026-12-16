using Pottmayer.Pandora.Modules.Files.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Files.Domain.Ports.Repositories;

public interface IUploadLinkRepository : IStandardRepository<UploadLink, Guid>
{
    Task<UploadLink?> FindByTokenHashAsync(string tokenHash, CancellationToken ct = default);
}
