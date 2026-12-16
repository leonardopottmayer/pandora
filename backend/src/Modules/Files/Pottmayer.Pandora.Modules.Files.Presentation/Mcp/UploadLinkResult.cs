namespace Pottmayer.Pandora.Modules.Files.Presentation.Mcp;

/// <summary><see cref="Url"/> takes one <c>POST</c> (multipart, field <c>file</c>) until <see cref="ExpiresAt"/>.</summary>
public sealed record UploadLinkResult(string Url, DateTimeOffset ExpiresAt);
