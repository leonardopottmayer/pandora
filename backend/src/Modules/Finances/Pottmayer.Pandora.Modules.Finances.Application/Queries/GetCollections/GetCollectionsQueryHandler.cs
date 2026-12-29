using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollections;

public sealed class GetCollectionsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetCollectionsQuery, IReadOnlyList<CollectionDto>>
{
    protected override async Task<Result<IReadOnlyList<CollectionDto>>> HandleAsync(GetCollectionsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var collections = await ctx.AcquireRepository<ICollectionRepository>().GetAllForUserAsync(input.UserId, token);
            return Result<IReadOnlyList<CollectionDto>>.Success(
                await CollectionTotals.LoadAsync(ctx, input.UserId, collections, token));
        }, cancellationToken: ct);
    }
}
