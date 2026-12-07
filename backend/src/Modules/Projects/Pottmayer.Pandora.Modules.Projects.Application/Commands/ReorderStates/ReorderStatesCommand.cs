using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.ReorderStates;

/// <param name="Ids">Every state of the type, in workflow order; the first is where new items start.</param>
public sealed record ReorderStatesInput(Guid UserId, string Key, Guid TypeId, IReadOnlyList<Guid> Ids);

/// <summary>Orders the states of an item type's workflow.</summary>
[RequiresPermission(ProjectsPermissions.Projects.Update)]
public sealed class ReorderStatesCommand(ReorderStatesInput input) : CommandBase<ReorderStatesInput, ItemTypeDto>(input);
