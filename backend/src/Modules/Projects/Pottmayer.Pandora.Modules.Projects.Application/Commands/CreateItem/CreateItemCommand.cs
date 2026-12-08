using System.Text.Json;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateItem;

/// <param name="Fields">Description and acceptance criteria are block documents (<c>{ "version": 1, "blocks": [...] }</c>).</param>
/// <param name="StateId">Null starts the item in its type's first state.</param>
/// <param name="Reason">One of the reasons of the move into the first state, when the workflow lists any.</param>
/// <param name="Custom">Custom field values by field id; fields left out start with the type's default.</param>
/// <param name="IterationId">An iteration of the project that is not closed; null leaves the item in the backlog.</param>
/// <param name="AreaId">An area of the project, or null.</param>
/// <param name="ReleaseId">A release of the project, or null.</param>
public sealed record CreateItemInput(
    Guid UserId, string ProjectKey, Guid ItemTypeId, Guid? ParentId, Guid? StateId, WorkItemFields Fields, string? Reason = null,
    IReadOnlyDictionary<Guid, JsonElement>? Custom = null, Guid? IterationId = null, Guid? AreaId = null, Guid? ReleaseId = null);

/// <summary>Creates a work item with the project's next number, ranked last, and its first revision.</summary>
[RequiresPermission(ProjectsPermissions.Items.Create)]
public sealed class CreateItemCommand(CreateItemInput input) : CommandBase<CreateItemInput, WorkItemDto>(input);
