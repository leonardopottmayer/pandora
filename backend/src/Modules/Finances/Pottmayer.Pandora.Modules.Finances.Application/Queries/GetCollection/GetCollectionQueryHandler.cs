using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCollection;

public sealed class GetCollectionQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetCollectionQuery, CollectionDto>
{
    protected override async Task<Result<CollectionDto>> HandleAsync(GetCollectionQuery request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var collection = await ctx.AcquireRepository<ICollectionRepository>()
                .FindByIdForUserAsync(input.CollectionId, input.UserId, token);
            if (collection is null)
                return Result<CollectionDto>.Failure([CollectionErrors.NotFound]);

            return Result<CollectionDto>.Success((await CollectionTotals.LoadAsync(ctx, input.UserId, [collection], token))[0]);
        }, cancellationToken: ct);
    }
}
