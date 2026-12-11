using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using Pottmayer.Pandora.Modules.Whiteboards.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPacks;

public sealed class GetPacksQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : QueryHandlerBase<GetPacksQuery, IReadOnlyList<PackDto>>
{
    protected override async Task<Result<IReadOnlyList<PackDto>>> HandleAsync(GetPacksQuery request, CancellationToken ct)
    {
        var packs = await factory.ExecuteAsync(WhiteboardsModule.DatabaseKey,
            (ctx, token) => ctx.AcquireRepository<IPackRepository>().ListUsableAsync(request.Input.UserId, timeProvider.GetUtcNow(), token),
            cancellationToken: ct);
        return Ok([.. packs.Select(PackDto.From)]);
    }
}
