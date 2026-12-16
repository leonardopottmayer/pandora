using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Assistant.Application.Commands.CompleteText;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Assistant.Application.Services;

/// <summary>Routes file reading through the Assistant's authorized text completion.</summary>
public sealed class FileReading(ISender sender) : IFileReading
{
    public async Task<Result<string>> ReadAsync(Guid userId, string instruction, string contentType, byte[] content, CancellationToken ct = default)
        => await sender.Send(new CompleteTextCommand(new CompleteTextInput(userId, instruction, "Read the attached file.", contentType, content)), ct);
}
