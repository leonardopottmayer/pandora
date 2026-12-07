namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>An item's lead time (created to completed) and cycle time (first in progress to completed), in days.</summary>
public sealed record LeadCycleItemDto(Guid Id, string Key, string Title, DateOnly CompletedOn, int LeadDays, int? CycleDays);
