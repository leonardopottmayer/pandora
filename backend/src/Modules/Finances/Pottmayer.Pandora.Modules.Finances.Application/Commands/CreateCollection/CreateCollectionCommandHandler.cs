using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Auditing;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCollection;

public sealed class CreateCollectionCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<CreateCollectionCommand, CollectionDto>
{
    protected override async Task<Result<CollectionDto>> HandleAsync(CreateCollectionCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!Collection.IsValidName(input.Name))
            return Fail(CollectionErrors.InvalidName);

        return await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<ICollectionRepository>();

            if (await repo.ExistsWithNameAsync(input.UserId, input.Name, null, token))
                return Result<CollectionDto>.Failure([CollectionErrors.NameAlreadyExists]);

            var collection = Collection.Create(input.UserId, input.Name, input.Color, timeProvider);
            await repo.AddAsync(collection, token);

            await ctx.RecordAsync(
                input.UserId, input.UserId, CollectionEvents.EntityType, collection.Id, CollectionEvents.Created,
                timeProvider.GetUtcNow(), new { name = collection.Name, color = collection.Color }, ct: token);

            return Result<CollectionDto>.Success(CollectionDto.Empty(collection));
        }, cancellationToken: ct);
    }
}
