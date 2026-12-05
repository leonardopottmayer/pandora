using Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetSources;

public sealed record GetSourcesInput(Guid UserId);

/// <summary>The budgets, accounts and currencies a new goal can follow (G2).</summary>
[RequiresPermission(GoalsPermissions.Goals.Read)]
public sealed class GetSourcesQuery(GetSourcesInput input) : QueryBase<GetSourcesInput, GoalSourceOptions>(input);
