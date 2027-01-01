using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.RemoveCollectionTransactions;

public sealed class RemoveCollectionTransactionsCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RemoveCollectionTransactionsCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(RemoveCollectionTransactionsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var ids = input.TransactionIds.Distinct().ToList();

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ICollectionRepository>().FindByIdForUserAsync(input.CollectionId, input.UserId, token) is null)
                return Result<int>.Failure([CollectionErrors.NotFound]);

            var existing = await ctx.AcquireRepository<ICollectionTransactionRepository>()
                .GetByCollectionAsync(input.CollectionId, ids, token);
            await CollectionLinks.RemoveAsync(ctx, input.UserId, input.CollectionId, existing, timeProvider, token);

            return Result<int>.Success(existing.Count);
        }, cancellationToken: ct);
    }
}
