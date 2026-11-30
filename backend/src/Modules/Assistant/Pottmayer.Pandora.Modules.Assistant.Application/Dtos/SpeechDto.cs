namespace Pottmayer.Pandora.Modules.Assistant.Application.Dtos;

/// <summary>A spoken reply: the audio and its media type (<c>audio/wav</c>).</summary>
public sealed record SpeechDto(byte[] Data, string MimeType);
