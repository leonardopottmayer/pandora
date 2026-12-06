namespace Pottmayer.Pandora.Modules.Admin.Application.Dtos;

/// <summary>An active API key in the admin list, with the account that owns it.</summary>
public sealed record AdminApiKeyDto(
    Guid Id,
    Guid OwnerId,
    string? OwnerName,
    string? OwnerEmail,
    string Name,
    string Kind,
    string KeyHint,
    string Access,
    IReadOnlyList<string> Permissions,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset CreatedAt);
