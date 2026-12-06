using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.RotateApiKey;

public sealed class RotateApiKeyCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RotateApiKeyCommand, ApiKeySecretDto>
{
    protected override async Task<Result<ApiKeySecretDto>> HandleAsync(RotateApiKeyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var secret = ApiKeySecrets.Generate();

        var key = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            var keys = ctx.AcquireRepository<IApiKeyRepository>();
            var found = await keys.FindActiveForUserAsync(input.ApiKeyId, input.UserId, token);
            if (found is null) return null;

            found.Rotate(ApiKeySecrets.Hash(secret), ApiKeySecrets.Hint(secret), timeProvider.GetUtcNow());
            await keys.UpdateAsync(found, token);
            return found;
        }, cancellationToken: ct);

        return key is null ? Fail(IdentityErrors.ApiKeyNotFound) : Ok(new ApiKeySecretDto(ApiKeyDto.From(key), secret));
    }
}
