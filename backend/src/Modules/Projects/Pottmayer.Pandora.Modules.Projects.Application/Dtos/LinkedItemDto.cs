namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>The item at the other end of a link.</summary>
public sealed record LinkedItemDto(Guid Id, string Key, string Title, Guid ItemTypeId, Guid StateId);
