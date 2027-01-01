using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SetTransactionCollections;

public sealed class SetTransactionCollectionsCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SetTransactionCollectionsCommand, IReadOnlyList<Guid>>
{
    protected override async Task<Result<IReadOnlyList<Guid>>> HandleAsync(SetTransactionCollectionsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var desired = input.CollectionIds.Distinct().ToList();

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ITransactionRepository>().FindByIdForUserAsync(input.TransactionId, input.UserId, token) is null)
                return Result<IReadOnlyList<Guid>>.Failure([TransactionErrors.NotFound]);

            if (await ctx.AcquireRepository<ICollectionRepository>().CountByIdsForUserAsync(desired, input.UserId, token) != desired.Count)
                return Result<IReadOnlyList<Guid>>.Failure([CollectionErrors.NotFound]);

            var existing = await ctx.AcquireRepository<ICollectionTransactionRepository>()
                .GetByTransactionAsync(input.TransactionId, token);

            foreach (var link in existing.Where(l => !desired.Contains(l.CollectionId)))
                await CollectionLinks.RemoveAsync(ctx, input.UserId, link.CollectionId, [link], timeProvider, token);
            foreach (var collectionId in desired.Except(existing.Select(l => l.CollectionId)))
                await CollectionLinks.AddAsync(ctx, input.UserId, collectionId, [input.TransactionId], timeProvider, token);

            return Result<IReadOnlyList<Guid>>.Success(desired);
        }, cancellationToken: ct);
    }
}
