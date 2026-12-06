using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <param name="AllowedParentTypeIds">The types an item of this type may sit under; empty means at the top.</param>
/// <param name="DescriptionTemplate">The block document a new item's description starts with.</param>
/// <param name="HiddenSystemFields">The system fields the type's form hides.</param>
/// <param name="Transitions">The allowed moves between states; empty means any state can go to any state.</param>
/// <param name="Fields">The custom fields on the type, in form order.</param>
public sealed record ItemTypeDto(
    Guid Id, Guid BacklogLevelId, string Name, string? Icon, string Color, IReadOnlyList<Guid> AllowedParentTypeIds,
    string? DescriptionTemplate, IReadOnlyList<string> HiddenSystemFields, bool IsEnabled, int Position,
    IReadOnlyList<StateDto> States, IReadOnlyList<TransitionDto> Transitions, IReadOnlyList<ItemTypeFieldDto> Fields)
{
    public static ItemTypeDto From(ItemType t, IEnumerable<ItemTypeField> typeFields) =>
        new(t.Id, t.BacklogLevelId, t.Name, t.Icon, t.Color, t.AllowedParentTypeIds, t.DescriptionTemplate, t.HiddenSystemFields,
            t.IsEnabled, t.Position, [.. t.States.OrderBy(s => s.Position).Select(StateDto.From)],
            [.. t.Transitions.Select(TransitionDto.From)],
            [.. typeFields.Where(f => f.ItemTypeId == t.Id).OrderBy(f => f.Position).Select(ItemTypeFieldDto.From)]);
}
