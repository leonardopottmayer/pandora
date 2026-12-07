using Pottmayer.Pandora.Modules.Projects.Domain.Querying;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A board in full: its column tree, lanes and cards.</summary>
/// <param name="CardFields">id, assignee, tags, storyPoints, remainingWork, childrenProgress, dueDate or custom field ids.</param>
/// <param name="Columns">The top-level columns, each with its children.</param>
/// <param name="Filter">The query tree a card must match to show; null shows every card.</param>
/// <param name="StyleRules">A card takes the color of the first rule it matches.</param>
/// <param name="UnmappedStates">States of the level's types (removed aside) that no leaf maps; their cards still show by the fallback.</param>
public sealed record BoardDto(
    Guid Id, string ProjectKey, Guid BacklogLevelId, string Kind, string Name, bool IsDefault, IReadOnlyList<string> CardFields,
    IReadOnlyList<BoardColumnDto> Columns, IReadOnlyList<BoardLaneDto> Lanes, IReadOnlyList<BoardCardDto> Cards,
    IReadOnlyList<BoardStateRefDto> UnmappedStates, QueryNode? Filter, IReadOnlyList<StyleRuleDto> StyleRules);
