using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// What every process edit starts with: the project, as its admin, and its item types (tracked, with states and
/// transitions). The unit of work saves whatever changed, even on a failure, so an edit checks before it changes.
/// </summary>
public static class ProcessEditor
{
    public static async Task<Result<(Project Project, IReadOnlyList<ItemType> Types)>> RequireTypesAsync(
        IDataContext ctx, string projectKey, Guid userId, CancellationToken ct)
    {
        var access = await ProjectAccess.RequireAsync(ctx, projectKey, userId, ProjectRole.Admin, ct);
        if (access.IsFailure) return Result<(Project, IReadOnlyList<ItemType>)>.Failure([.. access.Errors]);
        var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(access.Value!.Id, ct);
        return Result<(Project, IReadOnlyList<ItemType>)>.Success((access.Value!, types));
    }

    public static async Task<Result<(Project Project, IReadOnlyList<ItemType> Types, ItemType Type)>> RequireTypeAsync(
        IDataContext ctx, string projectKey, Guid userId, Guid typeId, CancellationToken ct)
    {
        var loaded = await RequireTypesAsync(ctx, projectKey, userId, ct);
        if (loaded.IsFailure) return Result<(Project, IReadOnlyList<ItemType>, ItemType)>.Failure([.. loaded.Errors]);
        var (project, types) = loaded.Value;
        return types.FirstOrDefault(t => t.Id == typeId) is { } type
            ? Result<(Project, IReadOnlyList<ItemType>, ItemType)>.Success((project, types, type))
            : Result<(Project, IReadOnlyList<ItemType>, ItemType)>.Failure([ProcessErrors.TypeNotFound]);
    }

    /// <summary>Allowed parents must be other types of the same project.</summary>
    public static Error? CheckParents(IReadOnlyList<ItemType> types, Guid typeId, IReadOnlyList<Guid> parentIds) =>
        parentIds.All(id => id != typeId && types.Any(t => t.Id == id)) ? null : ProcessErrors.InvalidParents;

    public static async Task<IReadOnlyList<ItemTypeDto>> ToDtosAsync(
        IDataContext ctx, Guid projectId, IEnumerable<ItemType> types, CancellationToken ct)
    {
        var typeFields = await ctx.AcquireRepository<ICustomFieldRepository>().ListTypeFieldsAsync(projectId, ct);
        return [.. types.Select(t => ItemTypeDto.From(t, typeFields))];
    }

    public static async Task<ItemTypeDto> ToDtoAsync(IDataContext ctx, Guid projectId, ItemType type, CancellationToken ct) =>
        (await ToDtosAsync(ctx, projectId, [type], ct))[0];
}
