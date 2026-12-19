using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <param name="PositionId">Null for a personal project.</param>
public sealed record ProjectDto(
    Guid Id, Guid? PositionId, string Name, string? Context, string? Role, string? Summary, string? Impact, DateOnly? StartDate,
    DateOnly? EndDate, string? Url, string? RepositoryUrl, Guid? NotesPageId, IReadOnlyList<Guid> TechnologyIds)
{
    public static ProjectDto From(Project p, IReadOnlyList<Guid> technologyIds) =>
        new(p.Id, p.PositionId, p.Name, p.Context, p.Role, p.Summary, p.Impact, p.StartDate, p.EndDate, p.Url, p.RepositoryUrl,
            p.NotesPageId, technologyIds);
}
