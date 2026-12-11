namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A dashboard with each widget's numbers, as an agent reads it in one call.</summary>
public sealed record DashboardDataDto(DashboardDto Dashboard, IReadOnlyList<WidgetDataDto> Widgets);
