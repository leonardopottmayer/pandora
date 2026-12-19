using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.ApproveDraft;

public sealed record ApproveDraftInput(Guid UserId, Guid DraftId);

/// <summary>Creates the draft's record (its pending parent draft first) and marks it approved.</summary>
[RequiresPermission(CareerPermissions.Inbox.Update)]
public sealed class ApproveDraftCommand(ApproveDraftInput input) : CommandBase<ApproveDraftInput, DraftDto>(input);
