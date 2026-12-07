using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLinks;

public sealed record GetLinksInput(Guid UserId, string ItemKey);

/// <summary>An item's links in both directions, read from its side, oldest first.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetLinksQuery(GetLinksInput input) : QueryBase<GetLinksInput, IReadOnlyList<ItemLinkDto>>(input);
