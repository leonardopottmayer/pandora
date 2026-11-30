namespace Pottmayer.Pandora.Modules.Assistant.Application.Dtos;

/// <summary>A voice the assistant can speak with: its name, <c>feminine</c> or <c>masculine</c>, and its character.</summary>
public sealed record VoiceDto(string Name, string Gender, string Character);
