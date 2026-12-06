using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.ApiKeys.GetApiKeys;

public sealed class GetApiKeysQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetApiKeysQuery, IReadOnlyList<ApiKeyDto>>
{
    protected override async Task<Result<IReadOnlyList<ApiKeyDto>>> HandleAsync(GetApiKeysQuery request, CancellationToken cancellationToken)
    {
        var keys = await factory.ExecuteAsync(IdentityModule.DatabaseKey, (ctx, ct) =>
            ctx.AcquireRepository<IApiKeyRepository>().ListActiveByUserAsync(request.Input.UserId, ct),
            cancellationToken: cancellationToken);

        return Ok(keys.Select(ApiKeyDto.From).ToList());
    }
}
