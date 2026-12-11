using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItems;

public sealed record GetItemsInput(Guid UserId, string ProjectKey, Guid? ItemTypeId, Guid? ParentId);

/// <summary>A project's items, by number, optionally only one type's or one parent's children. The tree comes from ParentId.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetItemsQuery(GetItemsInput input) : QueryBase<GetItemsInput, IReadOnlyList<WorkItemSummaryDto>>(input);
