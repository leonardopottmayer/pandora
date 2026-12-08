namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>
/// A project with its process: the levels of its hierarchy, its item types with their states, transitions and fields,
/// and its custom fields.
/// </summary>
public sealed record ProjectDetailDto(
    ProjectDto Project, IReadOnlyList<BacklogLevelDto> Levels, IReadOnlyList<ItemTypeDto> Types, IReadOnlyList<CustomFieldDto> Fields);
