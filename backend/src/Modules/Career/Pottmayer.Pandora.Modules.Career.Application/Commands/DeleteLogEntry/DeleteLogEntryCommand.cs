using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.DeleteLogEntry;

public sealed record DeleteLogEntryInput(Guid UserId, Guid LogEntryId);

/// <summary>Deletes a log entry.</summary>
[RequiresPermission(CareerPermissions.Log.Delete)]
public sealed class DeleteLogEntryCommand(DeleteLogEntryInput input) : CommandBase<DeleteLogEntryInput, bool>(input);
