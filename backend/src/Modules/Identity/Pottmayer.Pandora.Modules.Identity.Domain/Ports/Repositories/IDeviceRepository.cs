using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Tars.Data.Abstractions.Repositories;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;

public interface IDeviceRepository : IStandardRepository<Device, Guid>
{
    /// <summary>The device a key belongs to, if the key is a device's.</summary>
    Task<Device?> FindByApiKeyIdAsync(Guid apiKeyId, CancellationToken ct = default);

    /// <summary>The user's non-revoked devices, newest first.</summary>
    Task<IReadOnlyList<Device>> ListActiveByUserAsync(Guid userId, CancellationToken ct = default);
}
