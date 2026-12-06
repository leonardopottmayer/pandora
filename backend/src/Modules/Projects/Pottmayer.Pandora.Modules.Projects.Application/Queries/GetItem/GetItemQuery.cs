using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItem;

public sealed record GetItemInput(Guid UserId, string ItemKey);

/// <summary>An item in full, by its key (PAN-12).</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetItemQuery(GetItemInput input) : QueryBase<GetItemInput, WorkItemDto>(input);
