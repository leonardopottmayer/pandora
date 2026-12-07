namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A predecessor link: <paramref name="FromItemId"/> comes before <paramref name="ToItemId"/>.</summary>
public sealed record RoadmapDependencyDto(Guid FromItemId, Guid ToItemId);
