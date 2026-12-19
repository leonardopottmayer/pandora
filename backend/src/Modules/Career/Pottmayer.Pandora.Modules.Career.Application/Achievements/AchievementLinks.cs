using Pottmayer.Pandora.Modules.Career.Application.Services;
using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Career.Application.Achievements;

/// <summary>An achievement's position, project, source log entries and technologies, checked the way a log entry's are.</summary>
public static class AchievementLinks
{
    /// <summary>The position to store: a project's achievement is also its position's, so it comes from the project when left out.</summary>
    public static async Task<Result<ResolvedPosition>> ResolvePositionAsync(IDataContext ctx, Guid userId, Guid? positionId, Guid? projectId, CancellationToken ct)
    {
        if (projectId is { } pid)
        {
            var project = await ctx.AcquireRepository<IProjectRepository>().FindForUserAsync(pid, userId, ct);
            if (project is null) return Result<ResolvedPosition>.Failure([CareerErrors.ProjectNotFound]);
            if (positionId is not null && project.PositionId is not null && positionId != project.PositionId)
                return Result<ResolvedPosition>.Failure([CareerErrors.ProjectOutsidePosition]);
            positionId ??= project.PositionId;
        }
        if (positionId is { } id && await ctx.AcquireRepository<IPositionRepository>().FindForUserAsync(id, userId, ct) is null)
            return Result<ResolvedPosition>.Failure([CareerErrors.PositionNotFound]);
        return Result<ResolvedPosition>.Success(new ResolvedPosition(positionId));
    }

    /// <summary>Makes the achievement's sources and technologies exactly these, all of them the user's.</summary>
    public static async Task<Result> ReplaceAsync(
        IDataContext ctx, Guid userId, Guid achievementId, IReadOnlyCollection<Guid> logEntryIds, IReadOnlyCollection<Guid> technologyIds,
        TimeProvider time, CancellationToken ct)
    {
        var sources = logEntryIds.ToHashSet();
        if (sources.Count > 0)
        {
            var owned = (await ctx.AcquireRepository<ILogEntryRepository>().ListForUserAsync(userId, new LogEntryFilter(null, null, null, null), ct))
                .Select(e => e.Id).ToHashSet();
            if (!sources.IsSubsetOf(owned)) return Result.Failure([CareerErrors.LogEntryNotFound]);
        }
        await ctx.AcquireRepository<IAchievementRepository>().ReplaceSourcesAsync(achievementId, sources, ct);
        return await TechnologyLinks.ReplaceAsync(ctx.AcquireRepository<ITechnologyRepository>(), ctx.AcquireRepository<ITechnologyLinkRepository>(),
            userId, new TechnologyOwner(TechnologyOwnerKind.Achievement, achievementId), technologyIds, time, ct);
    }
}

/// <summary>The position an achievement keeps; null for none (a result cannot hold a null value).</summary>
public sealed record ResolvedPosition(Guid? Id);
