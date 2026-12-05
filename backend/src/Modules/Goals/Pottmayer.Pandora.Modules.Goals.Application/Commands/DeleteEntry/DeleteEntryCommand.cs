using Pottmayer.Pandora.Modules.Goals.Abstractions;
using Pottmayer.Pandora.Modules.Goals.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Goals.Application.Commands.DeleteEntry;

public sealed record DeleteEntryInput(Guid UserId, Guid GoalId, Guid EntryId);

/// <summary>Deletes one entry of a goal.</summary>
[RequiresPermission(GoalsPermissions.Entries.Delete)]
public sealed class DeleteEntryCommand(DeleteEntryInput input) : CommandBase<DeleteEntryInput, bool>(input);
