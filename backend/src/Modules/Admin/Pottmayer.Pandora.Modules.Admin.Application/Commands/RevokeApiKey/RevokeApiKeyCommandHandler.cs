using System.Text.Json;
using Pottmayer.Pandora.Modules.Admin.Abstractions;
using Pottmayer.Pandora.Modules.Admin.Domain.Entities;
using Pottmayer.Pandora.Modules.Admin.Domain.Errors;
using Pottmayer.Pandora.Modules.Admin.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Admin.Application.Commands.RevokeApiKey;

public sealed class RevokeApiKeyCommandHandler(
    IUnitOfWorkFactory factory, IApiKeyDirectory keys, IUserDirectory users, TimeProvider timeProvider)
    : CommandHandlerBase<RevokeApiKeyCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RevokeApiKeyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var key = await keys.RevokeAsync(input.ApiKeyId, ct);
        if (key is null)
            return Fail(AdminErrors.ApiKeyNotFound);

        // The key is gone from every list once revoked, so the audit keeps its name and owner readable.
        var owner = await users.FindAsync(key.UserId, ct);
        await factory.ExecuteAsync(AdminModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IAuditEntryRepository>().AddAsync(AuditEntry.Record(
                input.UserId, AuditEntry.ApiKeyRevoked, AuditEntry.ApiKeyTarget, key.Id.ToString(),
                before: JsonSerializer.Serialize(new { name = key.Name, owner = owner?.Name }), after: null, timeProvider), token),
            cancellationToken: ct);
        return Ok(true);
    }
}
