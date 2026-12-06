using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

/// <summary>What revoking a key means, wherever it is revoked from (its owner, an administrator).</summary>
internal static class ApiKeyRevocation
{
    /// <summary>Revokes the key and, when a computer holds it, the computer too.</summary>
    public static async Task RevokeAsync(IDataContext ctx, ApiKey key, DateTimeOffset now, CancellationToken ct)
    {
        key.Revoke(now);
        await ctx.AcquireRepository<IApiKeyRepository>().UpdateAsync(key, ct);

        var devices = ctx.AcquireRepository<IDeviceRepository>();
        if (await devices.FindByApiKeyIdAsync(key.Id, ct) is { } device)
        {
            device.Revoke(now);
            await devices.UpdateAsync(device, ct);
        }
    }

    /// <summary>The usage-log filter: <c>errors</c> = from 400 up, <c>denied</c> = exactly 403.</summary>
    public static (int? MinStatus, int? Status) RequestFilter(string? status) =>
        (status == "errors" ? 400 : null, status == "denied" ? 403 : null);
}
