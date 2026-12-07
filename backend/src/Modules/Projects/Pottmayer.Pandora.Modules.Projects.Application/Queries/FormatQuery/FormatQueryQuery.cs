using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.FormatQuery;

public sealed record FormatQueryInput(Guid UserId, string Key, Query Query);

/// <summary>Writes a query's filter and sort as text, custom fields by name.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class FormatQueryQuery(FormatQueryInput input) : QueryBase<FormatQueryInput, FormattedQueryDto>(input);
