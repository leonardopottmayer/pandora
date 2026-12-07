using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetSavedQueries;

public sealed record GetSavedQueriesInput(Guid UserId, string Key);

/// <summary>The caller's saved queries in the project and the ones others shared, by name.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetSavedQueriesQuery(GetSavedQueriesInput input) : QueryBase<GetSavedQueriesInput, IReadOnlyList<SavedQueryDto>>(input);
