using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>
/// Editing an existing item, shared by the single update and the bulk edit. Checking and applying are separate so a
/// bulk edit checks every item before changing any: the unit of work saves tracked changes even when the use case fails.
/// </summary>
public static class ItemEditor
{
    /// <summary>Every rule of an edit (type, state and workflow, parent, iteration, area, release, fields, custom values), changing nothing.</summary>
    public static async Task<Result<CheckedEdit>> CheckAsync(
        IDataContext ctx, ItemEditScope scope, WorkItem item, ItemEdit edit, CancellationToken ct)
    {
        // An item keeps a type that was disabled after it was created; only moving to a disabled type is refused.
        var resolved = ItemRules.Resolve(scope.Types, edit.ItemTypeId, edit.StateId, allowDisabled: edit.ItemTypeId == item.ItemTypeId);
        if (resolved.IsFailure) return Result<CheckedEdit>.Failure([.. resolved.Errors]);
        var (type, state) = resolved.Value;
        if (await ItemRules.CheckParentAsync(ctx, scope.Project.Id, type, edit.ParentId, item.Id, ct) is { } parentError)
            return Fail(parentError);
        if (IterationEditor.CheckItemIteration(scope.Iterations, item.IterationId, edit.IterationId) is { } iterationError)
            return Fail(iterationError);
        if (edit.AreaId is { } areaId && scope.Areas.All(a => a.Id != areaId)) return Fail(AreaErrors.NotFound);
        if (edit.ReleaseId is { } releaseId && scope.Releases.All(r => r.Id != releaseId)) return Fail(ReleaseErrors.NotFound);
        if (WorkItem.Check(edit.Fields) is { } fieldError) return Fail(fieldError);

        var custom = await CustomValues.ApplyAsync(ctx, scope.Project.Id, type, scope.Fields, scope.TypeFields, item.Custom, edit.Custom, ct);
        if (custom.IsFailure) return Result<CheckedEdit>.Failure([.. custom.Errors]);
        var reason = WorkflowRules.NextReason(item.StateId, state, edit.Reason, item.Reason);
        if (WorkflowRules.CheckTransition(type, item.StateId, state, reason) is { } transitionError) return Fail(transitionError);

        return Result<CheckedEdit>.Success(new CheckedEdit(item, edit, state, reason, custom.Value!));
    }

    /// <summary>
    /// Applies a checked edit and returns the fields that changed; <paramref name="keyOf"/> gives a parent's key for
    /// the history. The caller saves with <see cref="SaveAsync"/> when anything did.
    /// </summary>
    public static IReadOnlyList<FieldChange> Apply(ItemEditScope scope, CheckedEdit edit, Func<Guid?, string?> keyOf, TimeProvider timeProvider)
    {
        var (item, input) = (edit.Item, edit.Edit);
        var before = scope.Snapshot(item, keyOf(item.ParentId));
        if (item.Edit(input.ItemTypeId, input.ParentId, edit.State, input.Fields, timeProvider) is { } error)
            throw new InvalidOperationException($"A checked edit failed: {error.Code}.");
        item.SetReason(edit.Reason);
        item.SetCustom(edit.Custom);
        item.SetIteration(input.IterationId);
        item.SetArea(input.AreaId);
        item.SetRelease(input.ReleaseId);
        return ItemChanges.Diff(before, scope.Snapshot(item, keyOf(item.ParentId)));
    }

    /// <summary>Saves a changed item: a new version and one history entry with <paramref name="changes"/>.</summary>
    public static async Task SaveAsync(
        IDataContext ctx, WorkItem item, IReadOnlyList<FieldChange> changes, Guid userId, TimeProvider timeProvider, CancellationToken ct)
    {
        item.Touch(timeProvider);
        item.BumpVersion();
        await ctx.AcquireRepository<IWorkItemRepository>().UpdateAsync(item, ct);
        await ctx.AcquireRepository<IItemRevisionRepository>().AddAsync(ItemRevision.Create(item.Id, userId, changes, timeProvider), ct);
    }

    private static Result<CheckedEdit> Fail(Error error) => Result<CheckedEdit>.Failure([error]);
}
