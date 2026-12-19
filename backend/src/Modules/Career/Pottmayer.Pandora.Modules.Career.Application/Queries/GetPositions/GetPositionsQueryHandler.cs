using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetPositions;

public sealed class GetPositionsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetPositionsQuery, IReadOnlyList<PositionDto>>
{
    protected override async Task<Result<IReadOnlyList<PositionDto>>> HandleAsync(GetPositionsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        return Ok(await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var positions = (await ctx.AcquireRepository<IPositionRepository>().ListForUserAsync(input.UserId, token))
                .Where(p => input.CompanyId is null || p.CompanyId == input.CompanyId).ToList();
            var technologies = await TechnologyLinks.ByOwnerAsync(ctx.AcquireRepository<ITechnologyLinkRepository>(), [.. positions.Select(p => p.Id)], token);
            IReadOnlyList<PositionDto> dtos = [.. positions.Select(p => PositionDto.From(p, [.. technologies[p.Id]]))];
            return dtos;
        }, cancellationToken: ct));
    }
}
