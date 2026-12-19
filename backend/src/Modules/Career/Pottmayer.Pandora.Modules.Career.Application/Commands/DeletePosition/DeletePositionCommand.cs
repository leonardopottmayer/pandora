using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeletePosition;

public sealed record DeletePositionInput(Guid UserId, Guid PositionId);

/// <summary>Deletes a position without projects, with its salaries; its log entries stay, without the position.</summary>
[RequiresPermission(CareerPermissions.Positions.Delete)]
public sealed class DeletePositionCommand(DeletePositionInput input) : CommandBase<DeletePositionInput, bool>(input);
