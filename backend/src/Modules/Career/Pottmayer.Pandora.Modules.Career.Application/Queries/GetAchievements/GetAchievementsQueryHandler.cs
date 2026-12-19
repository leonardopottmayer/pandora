using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetAchievements;

public sealed class GetAchievementsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetAchievementsQuery, IReadOnlyList<AchievementDto>>
{
    protected override async Task<Result<IReadOnlyList<AchievementDto>>> HandleAsync(GetAchievementsQuery request, CancellationToken ct)
    {
        return Ok(await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var repository = ctx.AcquireRepository<IAchievementRepository>();
            var achievements = await repository.ListForUserAsync(request.Input.UserId, token);
            var ids = achievements.Select(a => a.Id).ToList();
            var technologies = await TechnologyLinks.ByOwnerAsync(ctx.AcquireRepository<ITechnologyLinkRepository>(), ids, token);
            var sources = await repository.SourcesAsync(ids, token);
            IReadOnlyList<AchievementDto> dtos = [.. achievements.Select(a => AchievementDto.From(a, [.. technologies[a.Id]], [.. sources[a.Id]]))];
            return dtos;
        }, cancellationToken: ct));
    }
}
