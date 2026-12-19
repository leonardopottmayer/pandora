using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateAchievement;

public sealed record UpdateAchievementInput(
    Guid UserId, Guid AchievementId, Guid? PositionId, Guid? ProjectId, string Title, string Format, string? Situation, string? Task,
    string? Action, string? Result, string? Metric, string Text, string Language, IReadOnlyList<Guid>? TechnologyIds,
    IReadOnlyList<Guid>? LogEntryIds);

/// <summary>Replaces an achievement's fields, sources and technologies.</summary>
[RequiresPermission(CareerPermissions.Achievements.Update)]
public sealed class UpdateAchievementCommand(UpdateAchievementInput input) : CommandBase<UpdateAchievementInput, AchievementDto>(input);
