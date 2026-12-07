using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// What the iteration use cases share: loading the project's tree with the user's role checked, the tree rules
/// (paths, subtrees, sibling names), an item's iteration check, moving items between iterations with history, and
/// the sprint's DTO.
/// </summary>
public static class IterationEditor
{
    public const string HistoryField = "iteration";

    public static async Task<Result<(Project Project, IReadOnlyList<Iteration> All)>> LoadAsync(
        IDataContext ctx, string projectKey, Guid userId, ProjectRole role, CancellationToken ct)
    {
        var access = await ProjectAccess.RequireAsync(ctx, projectKey, userId, role, ct);
        if (access.IsFailure) return Result<(Project, IReadOnlyList<Iteration>)>.Failure([.. access.Errors]);
        var all = await ctx.AcquireRepository<IIterationRepository>().ListForProjectAsync(access.Value!.Id, ct);
        return Result<(Project, IReadOnlyList<Iteration>)>.Success((access.Value!, all));
    }

    public static async Task<Result<(Project Project, IReadOnlyList<Iteration> All, Iteration Iteration)>> RequireAsync(
        IDataContext ctx, string projectKey, Guid userId, Guid iterationId, ProjectRole role, CancellationToken ct)
    {
        var loaded = await LoadAsync(ctx, projectKey, userId, role, ct);
        if (loaded.IsFailure) return Result<(Project, IReadOnlyList<Iteration>, Iteration)>.Failure([.. loaded.Errors]);
        var (project, all) = loaded.Value;
        return all.FirstOrDefault(i => i.Id == iterationId) is { } iteration
            ? Result<(Project, IReadOnlyList<Iteration>, Iteration)>.Success((project, all, iteration))
            : Result<(Project, IReadOnlyList<Iteration>, Iteration)>.Failure([IterationErrors.NotFound]);
    }

    public static IReadOnlyList<Iteration> ChildrenOf(IReadOnlyList<Iteration> all, Guid? parentId) =>
        [.. all.Where(i => i.ParentId == parentId).OrderBy(i => i.Position)];

    /// <summary>The iteration and every iteration below it.</summary>
    public static IReadOnlyList<Iteration> Subtree(IReadOnlyList<Iteration> all, Iteration iteration) =>
        [iteration, .. ChildrenOf(all, iteration.Id).SelectMany(c => Subtree(all, c))];

    /// <summary>Whether a sibling under <paramref name="parentId"/> other than <paramref name="exceptId"/> has the name, ignoring case.</summary>
    public static bool NameTaken(IReadOnlyList<Iteration> all, Guid? parentId, string name, Guid? exceptId) =>
        all.Any(i => i.ParentId == parentId && i.Id != exceptId && string.Equals(i.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>The names from the top down, such as <c>2026 › Q4 › Sprint 23</c>; null for no iteration.</summary>
    public static string? PathOf(IReadOnlyList<Iteration> all, Guid? iterationId)
    {
        var names = new List<string>();
        for (var current = all.FirstOrDefault(i => i.Id == iterationId); current is not null;
             current = all.FirstOrDefault(i => i.Id == current.ParentId))
            names.Insert(0, current.Name);
        return names.Count == 0 ? null : string.Join(Iteration.PathSeparator, names);
    }

    public static IReadOnlyList<IterationDto> Tree(IReadOnlyList<Iteration> all) => [.. ChildrenOf(all, null).Select(i => Node(all, i))];

    public static IterationDto Node(IReadOnlyList<Iteration> all, Iteration i) =>
        new(i.Id, i.ParentId, i.Name, i.StartDate, i.EndDate, i.Goal, i.State, i.DaysOff, i.Position, PathOf(all, i.Id)!, i.IsSprint,
            [.. ChildrenOf(all, i.Id).Select(c => Node(all, c))]);

    /// <summary>
    /// An item may go into an iteration of its project that is not closed; keeping the one it has is always allowed,
    /// so a finished item left in a closed sprint can still be edited.
    /// </summary>
    public static Error? CheckItemIteration(IReadOnlyList<Iteration> all, Guid? currentId, Guid? newId)
    {
        if (newId is not { } id || id == currentId) return null;
        if (all.FirstOrDefault(i => i.Id == id) is not { } iteration) return IterationErrors.NotFound;
        return iteration.IsClosed ? IterationErrors.Closed : null;
    }

    /// <summary>Puts each item in <paramref name="targetId"/> (null: the backlog), each with a history entry.</summary>
    public static async Task MoveItemsAsync(
        IDataContext ctx, IReadOnlyList<WorkItem> items, Guid? targetId, IReadOnlyList<Iteration> all, Guid userId,
        TimeProvider timeProvider, CancellationToken ct)
    {
        var repository = ctx.AcquireRepository<IWorkItemRepository>();
        var revisions = ctx.AcquireRepository<IItemRevisionRepository>();
        foreach (var item in items)
        {
            var change = new FieldChange(HistoryField, PathOf(all, item.IterationId), PathOf(all, targetId));
            item.SetIteration(targetId);
            item.Touch(timeProvider);
            item.BumpVersion();
            await repository.UpdateAsync(item, ct);
            await revisions.AddAsync(ItemRevision.Create(item.Id, userId, [change], timeProvider), ct);
        }
    }

    public static async Task<SprintDto> ToSprintDtoAsync(
        IDataContext ctx, Project project, IReadOnlyList<Iteration> all, Iteration sprint, CancellationToken ct)
    {
        var types = await ctx.AcquireRepository<IItemTypeRepository>().ListForProjectAsync(project.Id, ct);
        var levels = await ctx.AcquireRepository<IBacklogLevelRepository>().ListForProjectAsync(project.Id, ct);
        var requirementLevel = levels.FirstOrDefault(l => l.Kind == LevelKind.Requirement)?.Id;
        var categories = BoardEditor.Categories(types);
        var itemRepository = ctx.AcquireRepository<IWorkItemRepository>();
        var items = (await itemRepository.ListInIterationsAsync([sprint.Id], ct))
            .Where(i => categories.GetValueOrDefault(i.StateId) != StateCategory.Removed)
            .ToList();
        var numbers = await itemRepository.NumbersAsync(items.Select(i => i.ParentId).OfType<Guid>(), ct);

        var capacity = sprint.Capacity.OrderBy(c => c.UserId)
            .Select(c => new CapacityRowDto(c.UserId, c.HoursPerDay, c.DaysOff, sprint.CapacityHours(c)))
            .ToList();
        var planned = items.Where(i => categories.GetValueOrDefault(i.StateId) != StateCategory.Completed)
            .GroupBy(i => i.AssigneeId)
            .Select(g => new PlannedRowDto(g.Key, g.Sum(i => i.RemainingWork ?? 0)))
            .OrderBy(p => p.UserId is null).ThenBy(p => p.UserId)
            .ToList();
        var storyPoints = items.Where(i => types.FirstOrDefault(t => t.Id == i.ItemTypeId)?.BacklogLevelId == requirementLevel)
            .Sum(i => i.StoryPoints ?? 0);

        return new SprintDto(
            Node(all, sprint), sprint.WorkingDays().Count, capacity, planned, capacity.Sum(c => c.CapacityHours),
            planned.Sum(p => p.RemainingWork), storyPoints, [.. items.Select(i => BacklogItemDto.From(i, project.Key, numbers))]);
    }
}
