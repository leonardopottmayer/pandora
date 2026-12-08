namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A backlog level's items, by rank.</summary>
public sealed record BacklogDto(Guid LevelId, IReadOnlyList<BacklogItemDto> Items);
