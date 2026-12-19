using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateRuleProfile;

public sealed record UpdateRuleProfileInput(Guid UserId, Guid RuleProfileId, string Name, string Language, int? MaxPages, int? MinAchievementsPerPosition, int? MaxAchievementsPerPosition, string AchievementFormat, bool RequireMetric, IReadOnlyList<Guid>? HighlightTechnologyIds, string? Instructions);

/// <summary>Replaces a rule profile's rules; documents keep the copy they were saved with.</summary>
[RequiresPermission(CareerPermissions.Rules.Update)]
public sealed class UpdateRuleProfileCommand(UpdateRuleProfileInput input) : CommandBase<UpdateRuleProfileInput, RuleProfileDto>(input);
