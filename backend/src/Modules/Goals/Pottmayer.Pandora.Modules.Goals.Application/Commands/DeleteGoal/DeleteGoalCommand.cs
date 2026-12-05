using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteGoal;

public sealed record DeleteGoalInput(Guid UserId, Guid GoalId);

/// <summary>Deletes a goal made by mistake, with its targets and entries (archive keeps them).</summary>
[RequiresPermission(GoalsPermissions.Goals.Delete)]
public sealed class DeleteGoalCommand(DeleteGoalInput input) : CommandBase<DeleteGoalInput, bool>(input);
