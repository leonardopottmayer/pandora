using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetTrend;

public sealed record GetTrendInput(Guid UserId, string Key, DateOnly? From, DateOnly? To, Guid? SavedQueryId, string? Text);

/// <summary>Opened vs closed per week (12 weeks by default) of the items a saved query or a text matches; type = Bug by default.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetTrendQuery(GetTrendInput input) : QueryBase<GetTrendInput, TrendDto>(input);
