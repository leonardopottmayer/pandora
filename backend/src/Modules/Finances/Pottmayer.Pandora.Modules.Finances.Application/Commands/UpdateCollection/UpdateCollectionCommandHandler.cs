using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCollection;

public sealed class UpdateCollectionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateCollectionCommand, CollectionDto>
{
    protected override async Task<Result<CollectionDto>> HandleAsync(UpdateCollectionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!Collection.IsValidName(input.Name))
            return Fail(CollectionErrors.InvalidName);

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<ICollectionRepository>();

            var collection = await repo.FindByIdForUserAsync(input.CollectionId, input.UserId, token);
            if (collection is null)
                return Result<CollectionDto>.Failure([CollectionErrors.NotFound]);

            if (await repo.ExistsWithNameAsync(input.UserId, input.Name, collection.Id, token))
                return Result<CollectionDto>.Failure([CollectionErrors.NameAlreadyExists]);

            var diff = new
            {
                name = new { old = collection.Name, @new = input.Name.Trim() },
                color = new { old = collection.Color, @new = input.Color }
            };

            collection.Update(input.Name, input.Color);
            await repo.UpdateAsync(collection, token);

            await ctx.RecordAsync(
                input.UserId, input.UserId, CollectionEvents.EntityType, collection.Id, CollectionEvents.Updated,
                timeProvider.GetUtcNow(), diff, ct: token);

            return Result<CollectionDto>.Success((await CollectionTotals.LoadAsync(ctx, input.UserId, [collection], token))[0]);
        }, cancellationToken: ct);
    }
}
