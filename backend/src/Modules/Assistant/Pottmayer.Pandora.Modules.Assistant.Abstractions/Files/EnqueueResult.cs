namespace Pottmayer.Pandora.Modules.Assistant.Abstractions.Files;

/// <summary>
/// What a queue did with a shared file: <see cref="Kept"/> is false when it refused it. <see cref="ReadSummary"/>
/// is set when the module also read it and filed it (e.g. <c>R$ 42,90 · Padaria X · 15/12</c>).
/// </summary>
public sealed record EnqueueResult(bool Kept, string? ReadSummary = null);
