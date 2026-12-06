using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="AllowedParentTypeIds">The types an item of this type may sit under; empty means at the top.</param>
public sealed record ItemTypeDto(
    Guid Id, Guid BacklogLevelId, string Name, string? Icon, string Color, IReadOnlyList<Guid> AllowedParentTypeIds, bool IsEnabled,
    int Position, IReadOnlyList<StateDto> States)
{
    public static ItemTypeDto From(ItemType t) =>
        new(t.Id, t.BacklogLevelId, t.Name, t.Icon, t.Color, t.AllowedParentTypeIds, t.IsEnabled, t.Position,
            [.. t.States.OrderBy(s => s.Position).Select(StateDto.From)]);
}
