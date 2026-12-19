using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

public sealed record CredentialDto(
    Guid Id, string Kind, string Title, string? Institution, string? Level, DateOnly? StartDate, DateOnly? EndDate, string? Url,
    string? Details)
{
    public static CredentialDto From(Credential c) =>
        new(c.Id, c.Kind, c.Title, c.Institution, c.Level, c.StartDate, c.EndDate, c.Url, c.Details);
}
