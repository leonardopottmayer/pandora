using Pottmayer.Pandora.Modules.Career.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Career.Application.Dtos;

/// <param name="EndDate">Null while it is the current position.</param>
public sealed record PositionDto(
    Guid Id, Guid CompanyId, string Title, string EmploymentType, string? WorkMode, DateOnly StartDate, DateOnly? EndDate,
    string? Summary, Guid? NotesPageId, IReadOnlyList<Guid> TechnologyIds)
{
    public static PositionDto From(Position p, IReadOnlyList<Guid> technologyIds) =>
        new(p.Id, p.CompanyId, p.Title, p.EmploymentType, p.WorkMode, p.StartDate, p.EndDate, p.Summary, p.NotesPageId, technologyIds);
}
