using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.Passkeys.GetPasskeys;

public sealed class GetPasskeysQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetPasskeysQuery, IReadOnlyList<PasskeyDto>>
{
    protected override async Task<Result<IReadOnlyList<PasskeyDto>>> HandleAsync(GetPasskeysQuery request, CancellationToken cancellationToken)
    {
        var dtos = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, ct) =>
            (await ctx.AcquireRepository<IPasskeyRepository>().ListByUserAsync(request.Input.UserId, ct))
                .Select(PasskeyDto.From)
                .ToList(), cancellationToken: cancellationToken);

        return Ok(dtos);
    }
}
