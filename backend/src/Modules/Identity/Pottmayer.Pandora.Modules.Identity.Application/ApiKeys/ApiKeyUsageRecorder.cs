using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;

/// <summary>Writes one row of an API key's usage log (<c>idt011</c>): what the key did, and how it went.</summary>
public sealed class ApiKeyUsageRecorder(IUnitOfWorkFactory factory)
{
    public Task RecordAsync(
        Guid apiKeyId, Guid userId, string method, string operation, int status, int durationMs,
        string? ip, string? userAgent, DateTimeOffset occurredAt, CancellationToken ct = default)
    {
        var row = ApiKeyRequest.Record(apiKeyId, userId, method, operation, status, durationMs, ip, userAgent, occurredAt);

        return factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            await ctx.AcquireRepository<IApiKeyRequestRepository>().AddAsync(row, token);
            return true;
        }, cancellationToken: ct);
    }
}
