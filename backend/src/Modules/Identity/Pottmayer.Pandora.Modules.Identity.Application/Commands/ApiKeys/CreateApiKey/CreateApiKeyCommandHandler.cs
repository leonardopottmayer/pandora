using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.ApiKeys.CreateApiKey;

public sealed class CreateApiKeyCommandHandler(IUnitOfWorkFactory factory, ApiKeyRules rules, TimeProvider timeProvider)
    : CommandHandlerBase<CreateApiKeyCommand, ApiKeySecretDto>
{
    protected override async Task<Result<ApiKeySecretDto>> HandleAsync(CreateApiKeyCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var now = timeProvider.GetUtcNow();

        if (!ApiKeyKind.IsCreatable(input.Kind)) return Fail(IdentityErrors.InvalidApiKeyKind);
        if (await rules.CheckAsync(input.UserId, input.Name, input.Access, input.Permissions, input.ExpiresAt, now, ct) is { } error)
            return Fail(error);

        var secret = ApiKeySecrets.Generate();
        var key = ApiKey.Create(
            input.UserId, input.Name!, input.Kind!, ApiKeySecrets.Hash(secret), ApiKeySecrets.Hint(secret),
            input.Access!, input.Permissions ?? [], input.ExpiresAt, now);

        await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            await ctx.AcquireRepository<IApiKeyRepository>().AddAsync(key, token);
            return true;
        }, cancellationToken: ct);

        return Ok(new ApiKeySecretDto(ApiKeyDto.From(key), secret));
    }
}
