using System.Text.Json;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>An item as a card on a board, in its leaf and lane.</summary>
/// <param name="ChildDoneCount">The children in a completed-category state; removed children are not counted at all.</param>
/// <param name="Custom">The custom field values, a JSON object keyed by field id.</param>
/// <param name="StyleColor">The color of the board's first style rule the item matches; null when none.</param>
/// <param name="Rank">The card's order in its column; sort ordinally.</param>
public sealed record BoardCardDto(
    Guid ItemId, string Key, string Title, Guid ItemTypeId, Guid StateId, Guid ColumnId, Guid LaneId, int Version,
    Guid? AssigneeId, IReadOnlyList<string> Tags, decimal? StoryPoints, decimal? RemainingWork, DateOnly? DueDate,
    int ChildCount, int ChildDoneCount, JsonElement Custom, string Rank, string? StyleColor = null);
