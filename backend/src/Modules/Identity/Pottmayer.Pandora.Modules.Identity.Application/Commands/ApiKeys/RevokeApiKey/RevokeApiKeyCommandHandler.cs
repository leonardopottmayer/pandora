using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.RevokeApiKey;

public sealed class RevokeApiKeyCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RevokeApiKeyCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(RevokeApiKeyCommand request, CancellationToken ct)
    {
        var input = request.Input;

        var revoked = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var keys = ctx.AcquireRepository<IApiKeyRepository>();
            var key = await keys.FindActiveForUserAsync(input.ApiKeyId, input.UserId, token);
            if (key is null) return false;

            var now = timeProvider.GetUtcNow();
            key.Revoke(now);
            await keys.UpdateAsync(key, token);

            var devices = ctx.AcquireRepository<IDeviceRepository>();
            if (await devices.FindByApiKeyIdAsync(key.Id, token) is { } device)
            {
                device.Revoke(now);
                await devices.UpdateAsync(device, token);
            }
            return true;
        }, cancellationToken: ct);

        return revoked ? Ok(true) : Fail(IdentityErrors.ApiKeyNotFound);
    }
}
