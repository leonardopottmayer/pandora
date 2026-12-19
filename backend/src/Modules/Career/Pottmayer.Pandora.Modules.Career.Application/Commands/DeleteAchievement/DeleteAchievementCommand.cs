using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteAchievement;

public sealed record DeleteAchievementInput(Guid UserId, Guid AchievementId);

/// <summary>Deletes an achievement; its source log entries stay.</summary>
[RequiresPermission(CareerPermissions.Achievements.Delete)]
public sealed class DeleteAchievementCommand(DeleteAchievementInput input) : CommandBase<DeleteAchievementInput, bool>(input);
