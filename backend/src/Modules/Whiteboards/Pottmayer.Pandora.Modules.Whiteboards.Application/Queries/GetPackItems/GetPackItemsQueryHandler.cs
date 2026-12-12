using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Errors;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackItems;

public sealed class GetPackItemsQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : QueryHandlerBase<GetPackItemsQuery, IReadOnlyList<PackItemDto>>
{
    protected override async Task<Result<IReadOnlyList<PackItemDto>>> HandleAsync(GetPackItemsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var items = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey, async (ctx, token) =>
        {
            var packs = ctx.AcquireRepository<IPackRepository>();
            // ponytail: loads the user's usable packs to check one; a single-pack access query if the list grows large.
            var usable = await packs.ListUsableAsync(input.UserId, timeProvider.GetUtcNow(), token);
            return usable.Any(p => p.Id == input.PackId) ? await packs.ListItemsAsync(input.PackId, ct: token) : null;
        }, cancellationToken: ct);

        return items is null ? Fail([BoardErrors.PackNotFound]) : Ok([.. items.Select(PackItemDto.From)]);
    }
}
