using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.UpdateApiKey;

public sealed class UpdateApiKeyCommandHandler(IUnitOfWorkFactory factory, ApiKeyRules rules, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateApiKeyCommand, ApiKeyDto>
{
    protected override async Task<Result<ApiKeyDto>> HandleAsync(UpdateApiKeyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var now = timeProvider.GetUtcNow();

        if (await rules.CheckAsync(input.UserId, input.Name, input.Access, input.Permissions, input.ExpiresAt, now, ct) is { } error)
            return Fail(error);

        var key = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var keys = ctx.AcquireRepository<IApiKeyRepository>();
            var found = await keys.FindActiveForUserAsync(input.ApiKeyId, input.UserId, token);
            if (found is null) return null;

            found.Update(input.Name!, input.Access!, input.Permissions ?? [], input.ExpiresAt, now);
            await keys.UpdateAsync(found, token);
            return found;
        }, cancellationToken: ct);

        return key is null ? Fail(IdentityErrors.ApiKeyNotFound) : Ok(ApiKeyDto.From(key));
    }
}
