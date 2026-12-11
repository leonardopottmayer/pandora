using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Domain.Querying;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQueryChart;

public sealed record RunQueryChartInput(Guid UserId, string Key, Guid? SavedQueryId, Query? Query, string? Text, string Chart, string? GroupBy, string? SplitBy, string? Aggregate, DateOnly? From, DateOnly? To);

/// <summary>A query (saved, as a tree or as text) as a pie, bar, stacked bar or pivot grouped by a field, or as a trend (the flow of the items it matches now).</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class RunQueryChartQuery(RunQueryChartInput input) : QueryBase<RunQueryChartInput, QueryChartDto>(input);
