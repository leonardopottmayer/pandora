namespace Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;

/// <summary>
/// Every user's API keys, for the module that oversees them without owning them (Admin): lists, revokes
/// and reads their usage. Identity stays the owner of keys; secrets never leave it.
/// </summary>
public interface IApiKeyDirectory
{
    /// <summary>Every non-revoked key, newest first.</summary>
    Task<IReadOnlyList<DirectoryApiKey>> ListAsync(CancellationToken ct = default);

    /// <summary>
    /// Revokes the key (and its computer, for a <c>desktop</c> key). Returns the key as it was, or
    /// <c>null</c> when there is no such non-revoked key.
    /// </summary>
    Task<DirectoryApiKey?> RevokeAsync(Guid apiKeyId, CancellationToken ct = default);

    /// <summary>
    /// A page of the key's usage log, newest first, or <c>null</c> when there is no such key (revoked
    /// keys keep theirs). <paramref name="status"/>: <c>errors</c> (4xx and 5xx), <c>denied</c> (403) or null.
    /// </summary>
    Task<IReadOnlyList<DirectoryApiKeyRequest>?> ListRequestsAsync(
        Guid apiKeyId, string? status, DateTimeOffset? before, int limit, CancellationToken ct = default);
}

/// <summary>A key as other modules see it: never its secret, only its hint.</summary>
public sealed record DirectoryApiKey(
    Guid Id,
    Guid UserId,
    string Name,
    string Kind,
    string KeyHint,
    string Access,
    IReadOnlyList<string> Permissions,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastUsedAt,
    DateTimeOffset CreatedAt);

/// <summary>One row of a key's usage log.</summary>
public sealed record DirectoryApiKeyRequest(
    string Method, string Operation, int Status, int DurationMs, string? Ip, string? UserAgent, DateTimeOffset OccurredAt);
