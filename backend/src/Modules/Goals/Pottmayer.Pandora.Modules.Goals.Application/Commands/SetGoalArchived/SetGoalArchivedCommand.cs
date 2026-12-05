using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.SetGoalArchived;

public sealed record SetGoalArchivedInput(Guid UserId, Guid GoalId, bool Archived);

/// <summary>Archives a goal the user stopped following, keeping its history, or brings it back.</summary>
[RequiresPermission(GoalsPermissions.Goals.Update)]
public sealed class SetGoalArchivedCommand(SetGoalArchivedInput input) : CommandBase<SetGoalArchivedInput, GoalDto>(input);
