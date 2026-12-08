using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.DataContext;

namespace Pottmayer.Pandora.Modules.Projects.Application.Services;

/// <summary>The checks of an item against its project's process: its type, its state and its parent.</summary>
public static class ItemRules
{
    /// <summary>The type and state an item would have; <paramref name="stateId"/> null means the type's first state.</summary>
    public static Result<(ItemType Type, WorkflowState State)> Resolve(
        IReadOnlyList<ItemType> types, Guid typeId, Guid? stateId, bool allowDisabled)
    {
        var type = types.FirstOrDefault(t => t.Id == typeId);
        if (type is null || (!type.IsEnabled && !allowDisabled))
            return Result<(ItemType, WorkflowState)>.Failure([ItemErrors.InvalidType]);

        var state = stateId is { } id ? type.FindState(id) : type.InitialState;
        return state is null
            ? Result<(ItemType, WorkflowState)>.Failure([ItemErrors.InvalidState])
            : Result<(ItemType, WorkflowState)>.Success((type, state));
    }

    /// <summary>
    /// A parent must be an item of the same project whose type the child's type allows, and never the item itself or
    /// one of its descendants.
    /// </summary>
    public static async Task<Error?> CheckParentAsync(
        IDataContext ctx, Guid projectId, ItemType type, Guid? parentId, Guid? itemId, CancellationToken ct)
    {
        if (parentId is not { } id) return null;
        if (id == itemId) return ItemErrors.InvalidParent;

        var items = ctx.AcquireRepository<IWorkItemRepository>();
        var parent = await items.FindInProjectAsync(projectId, id, ct);
        if (parent is null || !type.AllowedParentTypeIds.Contains(parent.ItemTypeId)) return ItemErrors.InvalidParent;

        if (itemId is { } self && (await items.AncestorIdsAsync(id, ct)).Contains(self)) return ItemErrors.InvalidParent;
        return null;
    }
}
