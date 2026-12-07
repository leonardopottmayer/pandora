using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateItem;

/// <param name="Fields">Description and acceptance criteria are block documents (<c>{ "version": 1, "blocks": [...] }</c>).</param>
/// <param name="Version">The version the change was made on; another one means someone changed the item meanwhile.</param>
/// <param name="Reason">One of the reasons of the transition; with the state unchanged, null keeps the current one.</param>
/// <param name="Custom">Custom field values by field id, applied over the current ones; a null value clears a field.</param>
/// <param name="IterationId">The item's iteration after the save (null: the backlog); a new one must not be closed.</param>
/// <param name="AreaId">An area of the project; null leaves the item without one.</param>
/// <param name="ReleaseId">A release of the project; null leaves the item without one.</param>
public sealed record UpdateItemInput(
    Guid UserId, string ItemKey, int Version, Guid ItemTypeId, Guid? ParentId, Guid StateId, WorkItemFields Fields,
    string? Reason = null, IReadOnlyDictionary<Guid, JsonElement>? Custom = null, Guid? IterationId = null, Guid? AreaId = null,
    Guid? ReleaseId = null);

/// <summary>Saves every field of an item at once and records what changed in its history.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class UpdateItemCommand(UpdateItemInput input) : CommandBase<UpdateItemInput, WorkItemDto>(input);
