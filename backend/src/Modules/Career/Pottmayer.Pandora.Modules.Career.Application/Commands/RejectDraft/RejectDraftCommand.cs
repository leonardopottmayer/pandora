using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.RejectDraft;

public sealed record RejectDraftInput(Guid UserId, Guid DraftId);

/// <summary>Marks the draft rejected; nothing is created.</summary>
[RequiresPermission(CareerPermissions.Inbox.Update)]
public sealed class RejectDraftCommand(RejectDraftInput input) : CommandBase<RejectDraftInput, DraftDto>(input);
