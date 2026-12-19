using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogEntry;

public sealed record CreateLogEntryInput(Guid UserId, DateOnly? OccurredOn, string Kind, string Text, Guid? PositionId, Guid? ProjectId, IReadOnlyList<Guid>? TechnologyIds);

/// <summary>Notes the day's work: final at once, no draft (spec §6). The date defaults to the user's today.</summary>
[RequiresPermission(CareerPermissions.Log.Create)]
public sealed class CreateLogEntryCommand(CreateLogEntryInput input) : CommandBase<CreateLogEntryInput, LogEntryDto>(input);
