using System.Text.Json;
using Pottmayer.Pandora.Modules.Career.Abstractions;
using Pottmayer.Pandora.Modules.Career.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Career.Application.Commands.UpdateDraft;

/// <param name="Payload">The whole set of fields, in the draft kind's shape.</param>
public sealed record UpdateDraftInput(Guid UserId, Guid DraftId, JsonElement Payload);

/// <summary>Replaces a pending draft's fields before it is approved.</summary>
[RequiresPermission(CareerPermissions.Inbox.Update)]
public sealed class UpdateDraftCommand(UpdateDraftInput input) : CommandBase<UpdateDraftInput, DraftDto>(input);
