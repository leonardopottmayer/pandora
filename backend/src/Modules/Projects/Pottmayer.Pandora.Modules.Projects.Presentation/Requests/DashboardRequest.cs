using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Requests;

/// <param name="Widgets">The whole list; a widget without an id gets one.</param>
public sealed record DashboardRequest(string? Name, bool IsShared, IReadOnlyList<DashboardWidget>? Widgets);
