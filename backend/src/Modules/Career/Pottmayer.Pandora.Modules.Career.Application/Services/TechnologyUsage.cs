using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Career.Domain.Services;

namespace Pottmayer.Pandora.Modules.Career.Application.Services;

/// <summary>Where each technology was used and for how long (spec §5).</summary>
public static class TechnologyUsage
{
    public static async Task<IReadOnlyList<TechnologyDto>> DescribeAsync(
        IPositionRepository positionRepository, IProjectRepository projectRepository, ITechnologyLinkRepository linkRepository,
        Guid userId, IReadOnlyList<Technology> technologies, DateOnly today, CancellationToken ct)
    {
        var positions = (await positionRepository.ListForUserAsync(userId, ct)).ToDictionary(p => p.Id);
        var projects = (await projectRepository.ListForUserAsync(userId, ct)).ToDictionary(p => p.Id);
        var links = (await linkRepository.ListForUserAsync(userId, ct)).ToLookup(l => l.TechnologyId);

        return [.. technologies.Select(t =>
        {
            var own = links[t.Id].ToList();
            var positionIds = own.Where(l => l.PositionId is not null).Select(l => l.PositionId!.Value).ToList();
            var projectIds = own.Where(l => l.ProjectId is not null).Select(l => l.ProjectId!.Value).ToList();
            var periods = positionIds.Select(id => positions.GetValueOrDefault(id)).OfType<Position>().Select(TechnologyTime.Of)
                .Concat(projectIds.Select(id => projects.GetValueOrDefault(id)).OfType<Project>()
                    .Select(p => TechnologyTime.Of(p, p.PositionId is { } pos ? positions.GetValueOrDefault(pos) : null))
                    .OfType<TechnologyTime.Period>());
            return new TechnologyDto(t.Id, t.Name, t.Category, TechnologyTime.Months(periods, today), positionIds, projectIds,
                own.Count(l => l.LogEntryId is not null));
        })];
    }
}
