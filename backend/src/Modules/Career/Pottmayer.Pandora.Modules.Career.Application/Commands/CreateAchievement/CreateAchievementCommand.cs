using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateAchievement;

public sealed record CreateAchievementInput(
    Guid UserId, Guid? PositionId, Guid? ProjectId, string Title, string Format, string? Situation, string? Task, string? Action,
    string? Result, string? Metric, string Text, string Language, IReadOnlyList<Guid>? TechnologyIds, IReadOnlyList<Guid>? LogEntryIds);

/// <summary>Saves an achievement the user wrote (or accepted from "Write with AI"), with its sources and technologies.</summary>
[RequiresPermission(CareerPermissions.Achievements.Create)]
public sealed class CreateAchievementCommand(CreateAchievementInput input) : CommandBase<CreateAchievementInput, AchievementDto>(input);
