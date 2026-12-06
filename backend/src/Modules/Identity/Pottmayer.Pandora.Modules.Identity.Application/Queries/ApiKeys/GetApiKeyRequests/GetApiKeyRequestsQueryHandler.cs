using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.ApiKeys.GetApiKeyRequests;

public sealed class GetApiKeyRequestsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetApiKeyRequestsQuery, IReadOnlyList<ApiKeyRequestDto>>
{
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    protected override async Task<Result<IReadOnlyList<ApiKeyRequestDto>>> HandleAsync(GetApiKeyRequestsQuery request, CancellationToken cancellationToken)
    {
        var input = request.Input;
        var limit = Math.Clamp(input.Limit ?? DefaultLimit, 1, MaxLimit);
        var (minStatus, status) = ApiKeyRevocation.RequestFilter(input.Status);

        var rows = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, ct) =>
        {
            var key = await ctx.AcquireRepository<IApiKeyRepository>().GetByIdAsync(input.ApiKeyId, ct);
            if (key is null || key.UserId != input.UserId) return null;

            return await ctx.AcquireRepository<IApiKeyRequestRepository>()
                .ListByKeyAsync(key.Id, input.Before, minStatus, status, limit, ct);
        }, cancellationToken: cancellationToken);

        return rows is null ? Fail(IdentityErrors.ApiKeyNotFound) : Ok(rows.Select(ApiKeyRequestDto.From).ToList());
    }
}
