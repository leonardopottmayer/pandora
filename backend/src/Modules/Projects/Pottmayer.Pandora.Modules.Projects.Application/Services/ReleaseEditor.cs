using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>What the release use cases share: loading the project's releases with the user's role checked, and the name rule.</summary>
public static class ReleaseEditor
{
    public const string HistoryField = "release";

    public static async Task<Result<(Project Project, IReadOnlyList<Release> All)>> LoadAsync(
        IDataContext ctx, string projectKey, Guid userId, ProjectRole role, CancellationToken ct)
    {
        var access = await ProjectAccess.RequireAsync(ctx, projectKey, userId, role, ct);
        if (access.IsFailure) return Result<(Project, IReadOnlyList<Release>)>.Failure([.. access.Errors]);
        var all = await ctx.AcquireRepository<IReleaseRepository>().ListForProjectAsync(access.Value!.Id, ct);
        return Result<(Project, IReadOnlyList<Release>)>.Success((access.Value!, all));
    }

    /// <summary>Whether another release of the project has the name, ignoring case.</summary>
    public static bool NameTaken(IReadOnlyList<Release> all, string? name, Guid? exceptId) =>
        Release.CleanName(name) is { } clean && all.Any(r => r.Id != exceptId && string.Equals(r.Name, clean, StringComparison.OrdinalIgnoreCase));
}
