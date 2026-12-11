using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A dashboard in a list.</summary>
public sealed record DashboardSummaryDto(Guid Id, string Name, bool IsShared, Guid OwnerId, bool IsMine, int WidgetCount)
{
    public static DashboardSummaryDto From(Dashboard dashboard, Guid userId) =>
        new(dashboard.Id, dashboard.Name, dashboard.IsShared, dashboard.OwnerId, dashboard.OwnerId == userId, dashboard.ReadWidgets().Count);
}
