using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Pandora.Modules.Assistant.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Commands.Speak;

/// <param name="Voice">A voice to try instead of the profile's (the settings' "listen" button). Null uses the profile's.</param>
public sealed record SpeakInput(Guid UserId, string Text, string? Voice = null);

/// <summary>
/// Speaks a reply in the assistant's voice and persona, with the user's key. A command, not a query: it
/// makes a real, billed provider call.
/// </summary>
[RequiresPermission(AssistantPermissions.Commands.Run)]
public sealed class SpeakCommand(SpeakInput input) : CommandBase<SpeakInput, SpeechDto>(input);
