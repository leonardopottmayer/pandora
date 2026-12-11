namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>An item on the roadmap. Its bar runs from <paramref name="StartDate"/> to <paramref name="EndDate"/> (target date, else due date); both null when it has no dates.</summary>
public sealed record RoadmapItemDto(
    Guid Id, string Key, string Title, Guid ItemTypeId, Guid StateId, string Category, DateOnly? StartDate, DateOnly? EndDate,
    Guid? ReleaseId, Guid? ParentId);
