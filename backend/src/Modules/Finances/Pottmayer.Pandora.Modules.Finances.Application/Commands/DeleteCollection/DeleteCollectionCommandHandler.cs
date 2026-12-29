using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCollection;

public sealed class DeleteCollectionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<DeleteCollectionCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteCollectionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<ICollectionRepository>();

            var collection = await repo.FindByIdForUserAsync(input.CollectionId, input.UserId, token);
            if (collection is null)
                return Result<bool>.Failure([CollectionErrors.NotFound]);

            // Read first, so the audit keeps what the cascade is about to drop.
            var transactionIds = await ctx.AcquireRepository<ICollectionTransactionRepository>()
                .GetTransactionIdsAsync([collection.Id], token);

            await repo.RemoveAsync(collection, token);

            await ctx.RecordAsync(
                input.UserId, input.UserId, CollectionEvents.EntityType, collection.Id, CollectionEvents.Deleted,
                timeProvider.GetUtcNow(), new { name = collection.Name, transactionIds }, ct: token);

            return Result<bool>.Success(true);
        }, cancellationToken: ct);
    }
}
