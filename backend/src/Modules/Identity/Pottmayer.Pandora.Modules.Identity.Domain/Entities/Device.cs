using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;

namespace Pottmayer.Pandora.Modules.Identity.Domain.Entities;

/// <summary>
/// A paired computer — Pandora Desktop, a headless agent, a phone. It calls the API with its own
/// <see cref="ApiKey"/> of kind <c>desktop</c>, which holds the secret, the permissions and the last
/// use; the device holds what describes the machine. Revoking one revokes the other.
/// </summary>
public sealed class Device
{
    public const int NameMaxLength = 100;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public DevicePlatform Platform { get; private set; } = null!;
    public DeviceForm Form { get; private set; } = null!;
    public Guid ApiKeyId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }

    private Device() { }

    /// <summary>Callers validate with <see cref="IsValidName"/> first.</summary>
    public static Device Register(
        Guid userId, string name, DevicePlatform platform, DeviceForm form, Guid apiKeyId, DateTimeOffset now)
        => new()
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Name = name.Trim(),
            Platform = platform,
            Form = form,
            ApiKeyId = apiKeyId,
            CreatedAt = now
        };

    public bool IsActive => RevokedAt is null;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= NameMaxLength;
}
