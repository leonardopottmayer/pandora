using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLeadCycle;

public sealed record GetLeadCycleInput(Guid UserId, string Key, DateOnly? From, DateOnly? To, Guid? LevelId, Guid? SavedQueryId);

/// <summary>Lead and cycle time of the items completed in a range (90 days by default), with percentiles.</summary>
[RequiresPermission(ProjectsPermissions.Items.Read)]
public sealed class GetLeadCycleQuery(GetLeadCycleInput input) : QueryBase<GetLeadCycleInput, LeadCycleDto>(input);
