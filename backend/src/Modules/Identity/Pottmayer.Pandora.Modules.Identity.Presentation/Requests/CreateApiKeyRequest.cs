namespace Pottmayer.Pandora.Modules.Identity.Presentation.Requests;

public sealed record CreateApiKeyRequest(
    string? Name, string? Kind, string? Access, IReadOnlyList<string>? Permissions, DateTimeOffset? ExpiresAt);
