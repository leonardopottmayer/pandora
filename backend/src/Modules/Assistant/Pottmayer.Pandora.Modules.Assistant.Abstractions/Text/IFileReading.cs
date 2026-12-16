using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;

/// <summary>
/// Reads one file (an image or a PDF) with the user's enabled Assistant profile: the instruction says what to
/// extract, the answer is the model's text. The file goes to the user's AI provider.
/// </summary>
public interface IFileReading
{
    Task<Result<string>> ReadAsync(Guid userId, string instruction, string contentType, byte[] content, CancellationToken ct = default);
}
