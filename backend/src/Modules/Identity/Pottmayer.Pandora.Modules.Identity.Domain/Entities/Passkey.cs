namespace Pottmayer.Pandora.Modules.Identity.Domain.Entities;

/// <summary>
/// A passkey (WebAuthn credential) that signs the user in. The device or password manager keeps the private key;
/// this keeps the public key, the signature counter and what the user calls it. The checks live in Tars
/// (Pottmayer.Tars.Security.Passkeys); this is only what it stores.
/// </summary>
public sealed class Passkey
{
    public const int NameMaxLength = 100;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public byte[] CredentialId { get; private set; } = [];
    public byte[] PublicKey { get; private set; } = [];
    public long SignCount { get; private set; }
    public Guid? Aaguid { get; private set; }
    /// <summary>Comma-separated WebAuthn transports (<c>internal,hybrid</c>); null when the browser gave none.</summary>
    public string? Transports { get; private set; }
    public bool BackupEligible { get; private set; }
    /// <summary>A synced passkey (iCloud Keychain, Google Password Manager, Bitwarden).</summary>
    public bool BackedUp { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? LastUsedAt { get; private set; }

    private Passkey() { }

    /// <summary>Callers validate the name with <see cref="IsValidName"/> first.</summary>
    public static Passkey Register(
        Guid userId, byte[] credentialId, byte[] publicKey, long signCount, Guid? aaguid,
        IReadOnlyCollection<string> transports, bool backupEligible, bool backedUp, string name, DateTimeOffset now)
        => new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            CredentialId = credentialId,
            PublicKey = publicKey,
            SignCount = signCount,
            Aaguid = aaguid,
            Transports = transports.Count == 0 ? null : string.Join(',', transports),
            BackupEligible = backupEligible,
            BackedUp = backedUp,
            Name = name.Trim(),
            CreatedAt = now
        };

    public IReadOnlyList<string> TransportList => Transports?.Split(',') ?? [];

    public void Rename(string name) => Name = name.Trim();

    public void RecordUse(long signCount, bool backedUp, DateTimeOffset now)
    {
        SignCount = signCount;
        BackedUp = backedUp;
        LastUsedAt = now;
    }

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= NameMaxLength;
}
