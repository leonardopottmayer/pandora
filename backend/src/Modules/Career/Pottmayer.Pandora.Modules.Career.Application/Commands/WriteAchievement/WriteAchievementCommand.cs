using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.WriteAchievement;

public sealed record WriteAchievementInput(
    Guid UserId, string Format, string Language, IReadOnlyList<Guid>? LogEntryIds, Guid? ProjectId, Guid? PositionId, string? Notes);

/// <summary>
/// "Write with AI" (spec §8): proposes the fields and the finished text from log entries, a project and notes, and asks
/// what is missing. Nothing is saved; the user edits and saves with create or update.
/// </summary>
[RequiresPermission(CareerPermissions.Achievements.Create)]
public sealed class WriteAchievementCommand(WriteAchievementInput input) : CommandBase<WriteAchievementInput, AchievementProposalDto>(input);
