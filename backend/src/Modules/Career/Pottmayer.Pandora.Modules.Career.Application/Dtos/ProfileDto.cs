using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <summary>The resume header; empty fields until the user saves it.</summary>
public sealed record ProfileDto(
    string? FullName, string? Headline, string? Email, string? Phone, string? Location, IReadOnlyList<ProfileLink> Links,
    DateTimeOffset? UpdatedAt)
{
    public static ProfileDto From(Profile p) => new(p.FullName, p.Headline, p.Email, p.Phone, p.Location, p.Links, p.UpdatedAt);
}
