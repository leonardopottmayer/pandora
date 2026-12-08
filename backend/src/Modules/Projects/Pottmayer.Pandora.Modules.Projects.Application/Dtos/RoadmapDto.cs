namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A timeline of a level's items, their dependencies and the releases.</summary>
/// <param name="LevelId">The level shown: the one asked for, else the first portfolio level, else the top one.</param>
public sealed record RoadmapDto(
    Guid LevelId, IReadOnlyList<RoadmapItemDto> Items, IReadOnlyList<RoadmapDependencyDto> Dependencies, IReadOnlyList<RoadmapReleaseDto> Releases);
