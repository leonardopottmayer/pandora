using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.AddEntry;

/// <param name="Value">Ignored for a check goal, which always logs 1.</param>
public sealed record AddEntryInput(Guid UserId, Guid GoalId, DateOnly OccurredOn, TimeOnly? OccurredAt, decimal? Value, string? Note);

/// <summary>Logs a value on a goal for any day up to the user's today (GO-3).</summary>
[RequiresPermission(GoalsPermissions.Entries.Create)]
public sealed class AddEntryCommand(AddEntryInput input) : CommandBase<AddEntryInput, GoalEntryDto>(input);
