namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A widget's numbers: the report it shows (a burndown, a query chart, a count…), or why it cannot run (its saved query was deleted).</summary>
public sealed record WidgetDataDto(Guid WidgetId, string Kind, object? Data, string? Error);
