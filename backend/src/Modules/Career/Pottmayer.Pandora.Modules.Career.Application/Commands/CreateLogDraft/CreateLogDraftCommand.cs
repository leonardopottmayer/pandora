using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogDraft;

/// <param name="OccurredOn">Today in the user's time zone when null.</param>
/// <param name="Technologies">Names; matched to the user's technologies when the draft is approved.</param>
public sealed record CreateLogDraftInput(
    Guid UserId, string Text, string? Kind, DateOnly? OccurredOn, Guid? ProjectId, IReadOnlyList<string>? Technologies);

/// <summary>A log entry the Assistant or an agent heard, waiting in the inbox under "Assistant" (spec §7.3).</summary>
[RequiresPermission(CareerPermissions.Log.Create)]
public sealed class CreateLogDraftCommand(CreateLogDraftInput input) : CommandBase<CreateLogDraftInput, DraftDto>(input);
