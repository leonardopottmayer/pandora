using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateItem;

/// <param name="Fields">Description and acceptance criteria are block documents (<c>{ "version": 1, "blocks": [...] }</c>).</param>
/// <param name="Version">The version the change was made on; another one means someone changed the item meanwhile.</param>
public sealed record UpdateItemInput(
    Guid UserId, string ItemKey, int Version, Guid ItemTypeId, Guid? ParentId, Guid StateId, WorkItemFields Fields);

/// <summary>Saves every field of an item at once and records what changed in its history.</summary>
[RequiresPermission(ProjectsPermissions.Items.Update)]
public sealed class UpdateItemCommand(UpdateItemInput input) : CommandBase<UpdateItemInput, WorkItemDto>(input);
