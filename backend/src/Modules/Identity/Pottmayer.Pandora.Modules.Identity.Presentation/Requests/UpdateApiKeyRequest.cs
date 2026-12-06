namespace Pottmayer.Pandora.Modules.Identity.Presentation.Requests;

public sealed record UpdateApiKeyRequest(
    string? Name, string? Access, IReadOnlyList<string>? Permissions, DateTimeOffset? ExpiresAt);
