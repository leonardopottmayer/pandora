using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Application.Dtos;

/// <summary>A key as the keys screen shows it. The secret is never part of it; <see cref="KeyHint"/> tells keys apart.</summary>
public sealed record ApiKeyDto(
    Guid Id,
    string Name,
    string Kind,
    string KeyHint,
    string Access,
    IReadOnlyList<string> Permissions,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset CreatedAt)
{
    public static ApiKeyDto From(ApiKey k) =>
        new(k.Id, k.Name, k.Kind, k.KeyHint, k.Access, k.Permissions, k.ExpiresAt, k.LastUsedAt, k.CreatedAt);
}

/// <summary>The response to creating or rotating a key: the only time its secret is ever returned.</summary>
public sealed record ApiKeySecretDto(ApiKeyDto Key, string Secret);
