using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetProjects;

public sealed class GetProjectsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetProjectsQuery, IReadOnlyList<ProjectDto>>
{
    protected override async Task<Result<IReadOnlyList<ProjectDto>>> HandleAsync(GetProjectsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        return Ok(await factory.ExecuteAsync(CareerModule.DatabaseKey, async (ctx, token) =>
        {
            var projects = (await ctx.AcquireRepository<IProjectRepository>().ListForUserAsync(input.UserId, token))
                .Where(p => input.PositionId is null || p.PositionId == input.PositionId).ToList();
            var technologies = await TechnologyLinks.ByOwnerAsync(ctx.AcquireRepository<ITechnologyLinkRepository>(), [.. projects.Select(p => p.Id)], token);
            IReadOnlyList<ProjectDto> dtos = [.. projects.Select(p => ProjectDto.From(p, [.. technologies[p.Id]]))];
            return dtos;
        }, cancellationToken: ct));
    }
}
