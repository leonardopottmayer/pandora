namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A node of the area tree with its children.</summary>
/// <param name="Path">The names from the top down, such as <c>Backend › Identity</c>.</param>
public sealed record AreaDto(Guid Id, Guid? ParentId, string Name, int Position, string Path, IReadOnlyList<AreaDto> Children);
