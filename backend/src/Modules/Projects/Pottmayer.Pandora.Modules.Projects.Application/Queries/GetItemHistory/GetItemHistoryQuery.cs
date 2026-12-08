using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain.Storage;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetItemHistory;

public sealed record GetItemHistoryInput(Guid UserId, string ItemKey);

/// <summary>An item's revisions, newest first.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetItemHistoryQuery(GetItemHistoryInput input) : QueryBase<GetItemHistoryInput, IReadOnlyList<RevisionDto>>(input);
