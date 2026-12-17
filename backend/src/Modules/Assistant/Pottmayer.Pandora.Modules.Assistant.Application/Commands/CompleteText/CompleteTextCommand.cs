using Pottmayer.Pandora.Modules.Assistant.Abstractions;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Commands.CompleteText;

/// <param name="FileContentType">With <paramref name="FileContent"/>: a file (image, PDF) sent along with the text.</param>
public sealed record CompleteTextInput(
    Guid UserId, string Instruction, string Text, string? FileContentType = null, byte[]? FileContent = null);

/// <summary>Generates text for another module using the user's Assistant settings and permissions.</summary>
[RequiresPermission(AssistantPermissions.Commands.Run)]
public sealed class CompleteTextCommand(CompleteTextInput input) : CommandBase<CompleteTextInput, string>(input);
