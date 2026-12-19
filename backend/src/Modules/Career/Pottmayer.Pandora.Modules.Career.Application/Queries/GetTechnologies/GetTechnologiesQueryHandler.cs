using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetTechnologies;

public sealed class GetTechnologiesQueryHandler(IUnitOfWorkFactory factory, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : QueryHandlerBase<GetTechnologiesQuery, IReadOnlyList<TechnologyDto>>
{
    protected override async Task<Result<IReadOnlyList<TechnologyDto>>> HandleAsync(GetTechnologiesQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var today = await timeZones.ResolveTodayAsync(input.UserId, timeProvider.GetUtcNow(), ct);
        return Ok(await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var technologies = await ctx.AcquireRepository<ITechnologyRepository>().ListForUserAsync(input.UserId, token);
            return await TechnologyUsage.DescribeAsync(ctx.AcquireRepository<IPositionRepository>(), ctx.AcquireRepository<IProjectRepository>(),
                ctx.AcquireRepository<ITechnologyLinkRepository>(), input.UserId, technologies, today, token);
        }, cancellationToken: ct));
    }
}
