using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.AddCollectionTransactions;

public sealed class AddCollectionTransactionsCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<AddCollectionTransactionsCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(AddCollectionTransactionsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var ids = input.TransactionIds.Distinct().ToList();

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ICollectionRepository>().FindByIdForUserAsync(input.CollectionId, input.UserId, token) is null)
                return Result<int>.Failure([CollectionErrors.NotFound]);

            // All or nothing: one unknown or foreign id rejects the whole request.
            if (await ctx.AcquireRepository<ITransactionRepository>().CountByIdsForUserAsync(ids, input.UserId, token) != ids.Count)
                return Result<int>.Failure([TransactionErrors.NotFound]);

            var existing = await ctx.AcquireRepository<ICollectionTransactionRepository>()
                .GetByCollectionAsync(input.CollectionId, ids, token);
            var added = ids.Except(existing.Select(l => l.TransactionId)).ToList();
            await CollectionLinks.AddAsync(ctx, input.UserId, input.CollectionId, added, timeProvider, token);

            return Result<int>.Success(added.Count);
        }, cancellationToken: ct);
    }
}
