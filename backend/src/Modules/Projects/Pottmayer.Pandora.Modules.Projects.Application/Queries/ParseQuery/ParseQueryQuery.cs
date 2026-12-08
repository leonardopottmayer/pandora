using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.ParseQuery;

public sealed record ParseQueryInput(Guid UserId, string Key, string Text);

/// <summary>Reads a query text into its tree (filter and sort) and checks it against the project.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class ParseQueryQuery(ParseQueryInput input) : QueryBase<ParseQueryInput, ParsedQueryDto>(input);
