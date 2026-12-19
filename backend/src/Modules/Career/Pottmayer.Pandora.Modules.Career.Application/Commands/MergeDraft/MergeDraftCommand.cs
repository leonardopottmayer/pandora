using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.MergeDraft;

/// <param name="TargetId">The record to merge into; the draft's suggested match when null.</param>
public sealed record MergeDraftInput(Guid UserId, Guid DraftId, Guid? TargetId);

/// <summary>Fills only the empty fields of an existing record of the draft's kind, adds its technologies, and marks it merged.</summary>
[RequiresPermission(CareerPermissions.Inbox.Update)]
public sealed class MergeDraftCommand(MergeDraftInput input) : CommandBase<MergeDraftInput, DraftDto>(input);
