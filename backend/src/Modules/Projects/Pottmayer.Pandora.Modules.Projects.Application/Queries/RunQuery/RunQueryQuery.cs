using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQuery;

/// <param name="Query">The query as a tree; give it or <paramref name="Text"/>, not both.</param>
/// <param name="Text">The query as text (filter and sort; default columns).</param>
public sealed record RunQueryInput(Guid UserId, string Key, Query? Query, string? Text);

/// <summary>Runs a query over the project's items: flat or tree, columns, sort, group by with counts and sums, at most 1000 rows.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class RunQueryQuery(RunQueryInput input) : QueryBase<RunQueryInput, QueryResultDto>(input);
