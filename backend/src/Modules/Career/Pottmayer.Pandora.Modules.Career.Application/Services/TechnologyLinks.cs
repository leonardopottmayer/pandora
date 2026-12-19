using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Career.Domain.Errors;
using Pottmayer.Pandora.Modules.Career.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Career.Application.Services;

/// <summary>The technologies attached to a position, project or log entry (car007).</summary>
public static class TechnologyLinks
{
    /// <summary>Makes the owner's technologies exactly <paramref name="technologyIds"/>, all of them the user's.</summary>
    public static async Task<Result> ReplaceAsync(
        ITechnologyRepository technologies, ITechnologyLinkRepository links, Guid userId, TechnologyOwner owner,
        IReadOnlyCollection<Guid> technologyIds, TimeProvider time, CancellationToken ct)
    {
        var wanted = technologyIds.ToHashSet();
        var owned = (await technologies.ListForUserAsync(userId, ct)).Select(t => t.Id).ToHashSet();
        if (!wanted.IsSubsetOf(owned)) return Result.Failure([CareerErrors.TechnologyNotFound]);

        var current = await links.ListForOwnersAsync([owner.Id], ct);
        foreach (var link in current.Where(l => !wanted.Contains(l.TechnologyId)))
            await links.RemoveAsync(link, ct);
        foreach (var id in wanted.Except(current.Select(l => l.TechnologyId)))
            await links.AddAsync(TechnologyLink.Create(id, owner, time), ct);
        return Result.Success();
    }

    /// <summary>Each owner's technology ids.</summary>
    public static async Task<ILookup<Guid, Guid>> ByOwnerAsync(
        ITechnologyLinkRepository links, IReadOnlyCollection<Guid> ownerIds, CancellationToken ct) =>
        (await links.ListForOwnersAsync(ownerIds, ct)).ToLookup(l => l.OwnerId, l => l.TechnologyId);
}
