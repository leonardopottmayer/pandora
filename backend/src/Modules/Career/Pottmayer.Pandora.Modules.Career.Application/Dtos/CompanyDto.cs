using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

public sealed record CompanyDto(Guid Id, string Name, string? Website, string? Location, Guid? NotesPageId, DateTimeOffset CreatedAt)
{
    public static CompanyDto From(Company c) => new(c.Id, c.Name, c.Website, c.Location, c.NotesPageId, c.CreatedAt);
}
