using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransactionCollections;

public sealed class GetTransactionCollectionsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetTransactionCollectionsQuery, IReadOnlyList<Guid>>
{
    protected override async Task<Result<IReadOnlyList<Guid>>> HandleAsync(GetTransactionCollectionsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ITransactionRepository>().FindByIdForUserAsync(input.TransactionId, input.UserId, token) is null)
                return Result<IReadOnlyList<Guid>>.Failure([TransactionErrors.NotFound]);

            var links = await ctx.AcquireRepository<ICollectionTransactionRepository>().GetByTransactionAsync(input.TransactionId, token);
            return Result<IReadOnlyList<Guid>>.Success([.. links.Select(l => l.CollectionId)]);
        }, cancellationToken: ct);
    }
}
