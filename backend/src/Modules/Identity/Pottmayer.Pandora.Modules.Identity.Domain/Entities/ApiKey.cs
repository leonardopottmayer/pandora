using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Entities;

/// <summary>
/// A key that calls the API on its owner's behalf: an agent through MCP, an integration, Pandora
/// Desktop. A <see cref="ApiKeyAccess.Listed"/> key holds at most its <see cref="Permissions"/>, always
/// bounded by the owner's own; a <see cref="ApiKeyAccess.Full"/> key follows the owner's. Only the
/// SHA-256 of the key is persisted; the plaintext is shown once, at creation or rotation.
/// </summary>
public sealed class ApiKey
{
    public const int NameMaxLength = 100;

    /// <summary>How stale <see cref="LastUsedAt"/> may get before a request writes it again.</summary>
    private static readonly TimeSpan LastUsedResolution = TimeSpan.FromMinutes(5);

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Kind { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public string KeyHint { get; private set; } = string.Empty;
    public string Access { get; private set; } = string.Empty;
    public string[] Permissions { get; private set; } = [];
    public DateTimeOffset? ExpiresAt { get; private set; }
    public DateTimeOffset? LastUsedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private ApiKey() { }

    /// <summary>Callers validate the name, kind, access and permissions first.</summary>
    public static ApiKey Create(
        Guid userId, string name, string kind, string keyHash, string keyHint,
        string access, IEnumerable<string> permissions, DateTimeOffset? expiresAt, DateTimeOffset now)
        => new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Name = name.Trim(),
            Kind = kind,
            KeyHash = keyHash,
            KeyHint = keyHint,
            Access = access,
            Permissions = Normalize(access, permissions),
            ExpiresAt = expiresAt,
            CreatedAt = now,
            UpdatedAt = now,
        };

    public bool IsUsableAt(DateTimeOffset now) => RevokedAt is null && (ExpiresAt is null || ExpiresAt > now);

    public void Update(string name, string access, IEnumerable<string> permissions, DateTimeOffset? expiresAt, DateTimeOffset now)
    {
        Name = name.Trim();
        Access = access;
        Permissions = Normalize(access, permissions);
        ExpiresAt = expiresAt;
        UpdatedAt = now;
    }

    /// <summary>A new secret for the same key: the old one fails from now on.</summary>
    public void Rotate(string keyHash, string keyHint, DateTimeOffset now)
    {
        KeyHash = keyHash;
        KeyHint = keyHint;
        UpdatedAt = now;
    }

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    /// <summary>Records a request made with the key; returns false when the last record is recent enough to skip the write.</summary>
    public bool Touch(DateTimeOffset now)
    {
        if (LastUsedAt is { } last && now - last < LastUsedResolution) return false;
        LastUsedAt = now;
        return true;
    }

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= NameMaxLength;

    // A full key follows its owner: a list would only go stale.
    private static string[] Normalize(string access, IEnumerable<string> permissions) =>
        access == ApiKeyAccess.Full ? [] : [.. permissions.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
}
