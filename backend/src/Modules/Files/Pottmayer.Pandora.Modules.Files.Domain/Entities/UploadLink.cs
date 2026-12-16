namespace Pottmayer.Pandora.Modules.Files.Domain.Entities;

/// <summary>
/// A one-time, short-lived link that lets an agent send one file to the user's library over plain HTTP,
/// so the bytes never pass through the model (fil013). Only the SHA-256 of the token is kept.
/// </summary>
public sealed class UploadLink
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }

    /// <summary>Where the file goes; null is the library's root.</summary>
    public Guid? FolderId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? UsedAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private UploadLink() { }

    public static UploadLink Issue(Guid userId, Guid? folderId, string tokenHash, DateTimeOffset now) =>
        new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            FolderId = folderId,
            TokenHash = tokenHash,
            ExpiresAt = now + Lifetime,
            CreatedAt = now,
        };

    public bool IsUsable(DateTimeOffset now) => UsedAt is null && ExpiresAt > now;

    public void Use(DateTimeOffset now) => UsedAt = now;
}
