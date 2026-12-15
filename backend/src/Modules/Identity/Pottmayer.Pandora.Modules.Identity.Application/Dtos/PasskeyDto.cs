using System.Text.Json;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;

namespace Pottmayer.Pandora.Modules.Identity.Application.Dtos;

public sealed record PasskeyDto(Guid Id, string Name, bool BackedUp, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt)
{
    public static PasskeyDto From(Passkey p) => new(p.Id, p.Name, p.BackedUp, p.CreatedAt, p.LastUsedAt);
}

/// <summary>An open passkey ceremony: <see cref="Options"/> is the WebAuthn JSON the browser parses.</summary>
public sealed record PasskeyCeremonyDto(string CeremonyId, JsonElement Options)
{
    public static PasskeyCeremonyDto From(Pottmayer.Tars.Security.Passkeys.Abstractions.PasskeyCeremony c) =>
        new(c.CeremonyId, JsonDocument.Parse(c.OptionsJson).RootElement.Clone());
}
