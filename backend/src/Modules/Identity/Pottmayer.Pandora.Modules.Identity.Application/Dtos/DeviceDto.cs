using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Application.Dtos;

public sealed record DeviceDto(
    Guid Id,
    string Name,
    string Platform,
    string Form,
    IReadOnlyList<string> Scopes,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastSeenAt)
{
    /// <summary><see cref="Scopes"/> and <see cref="LastSeenAt"/> come from the device's key.</summary>
    public static DeviceDto From(Device d, ApiKey key) =>
        new(d.Id, d.Name, d.Platform.Value, d.Form.Value, key.Permissions, d.CreatedAt, key.LastUsedAt);
}

/// <summary>The pairing response: the device and its key — the only time the key is ever returned.</summary>
public sealed record DeviceRegistrationDto(DeviceDto Device, string Key);
