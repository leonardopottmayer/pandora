using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Pandora.Modules.Career.Domain.Values;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateRuleProfile;

public sealed record CreateRuleProfileInput(Guid UserId, string Name, string Language, int? MaxPages, int? MinAchievementsPerPosition, int? MaxAchievementsPerPosition, string AchievementFormat, bool RequireMetric, IReadOnlyList<Guid>? HighlightTechnologyIds, string? Instructions);

/// <summary>Saves a rule profile.</summary>
[RequiresPermission(CareerPermissions.Rules.Create)]
public sealed class CreateRuleProfileCommand(CreateRuleProfileInput input) : CommandBase<CreateRuleProfileInput, RuleProfileDto>(input);
