using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Queries.GetRuleProfiles;

public sealed record GetRuleProfilesInput(Guid UserId);

/// <summary>The user's rule profiles, by name.</summary>
[RequiresPermission(CareerPermissions.Rules.Read)]
public sealed class GetRuleProfilesQuery(GetRuleProfilesInput input) : QueryBase<GetRuleProfilesInput, IReadOnlyList<RuleProfileDto>>(input);
