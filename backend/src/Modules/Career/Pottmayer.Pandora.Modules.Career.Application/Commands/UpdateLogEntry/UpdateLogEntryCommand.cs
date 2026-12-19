using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateLogEntry;

public sealed record UpdateLogEntryInput(Guid UserId, Guid LogEntryId, DateOnly OccurredOn, string Kind, string Text, Guid? PositionId, Guid? ProjectId, IReadOnlyList<Guid>? TechnologyIds);

/// <summary>Replaces a log entry's fields and technologies.</summary>
[RequiresPermission(CareerPermissions.Log.Update)]
public sealed class UpdateLogEntryCommand(UpdateLogEntryInput input) : CommandBase<UpdateLogEntryInput, LogEntryDto>(input);
