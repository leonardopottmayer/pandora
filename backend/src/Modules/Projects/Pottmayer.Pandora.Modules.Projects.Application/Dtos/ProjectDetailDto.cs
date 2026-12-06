namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A project with its process: the levels of its hierarchy and its item types with their states.</summary>
public sealed record ProjectDetailDto(ProjectDto Project, IReadOnlyList<BacklogLevelDto> Levels, IReadOnlyList<ItemTypeDto> Types);
