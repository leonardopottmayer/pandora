namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="CardCount">The cards in the column's subtree.</param>
public sealed record BoardColumnDto(
    Guid Id, Guid? ParentId, string Name, string? Color, int? WipLimit, string? DefinitionOfDone, int Position, bool IsLeaf,
    IReadOnlyList<BoardStateRefDto> Mappings, int CardCount, IReadOnlyList<BoardColumnDto> Children);
