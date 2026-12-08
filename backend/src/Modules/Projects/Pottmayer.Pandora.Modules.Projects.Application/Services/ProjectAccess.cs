using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// The one checkpoint of every use case: the user's role in the project, from its members. Not being a member is a
/// 404, like another user's resource elsewhere; a role too low is a 403.
/// </summary>
public static class ProjectAccess
{
    public static async Task<Result<Project>> RequireAsync(
        IDataContext ctx, string projectKey, Guid userId, ProjectRole role, CancellationToken ct)
    {
        var project = await ctx.AcquireRepository<IProjectRepository>().FindByKeyAsync(projectKey.Trim(), ct);
        return Check(project, userId, role);
    }

    /// <summary>The project and the item behind a key such as <c>PAN-12</c>.</summary>
    public static async Task<Result<(Project Project, WorkItem Item)>> RequireItemAsync(
        IDataContext ctx, string itemKey, Guid userId, ProjectRole role, CancellationToken ct)
    {
        if (ItemKey.TryParse(itemKey) is not { } key) return Result<(Project, WorkItem)>.Failure([ItemErrors.NotFound]);

        var access = await RequireAsync(ctx, key.ProjectKey, userId, role, ct);
        if (access.IsFailure)
            return Result<(Project, WorkItem)>.Failure([.. access.Errors.Select(e => e.Code == ProjectErrors.NotFound.Code ? ItemErrors.NotFound : e)]);

        var item = await ctx.AcquireRepository<IWorkItemRepository>().FindByNumberAsync(access.Value!.Id, key.Number, ct);
        return item is null
            ? Result<(Project, WorkItem)>.Failure([ItemErrors.NotFound])
            : Result<(Project, WorkItem)>.Success((access.Value!, item));
    }

    private static Result<Project> Check(Project? project, Guid userId, ProjectRole required) =>
        project?.RoleOf(userId) switch
        {
            null => Result<Project>.Failure([ProjectErrors.NotFound]),
            var role when !role.Includes(required) => Result<Project>.Failure([ProjectErrors.Forbidden]),
            _ => Result<Project>.Success(project!),
        };
}
