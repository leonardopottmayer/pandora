using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Projects.Application.Dtos;

/// <summary>A dashboard with its widgets.</summary>
/// <param name="IsMine">The caller owns it, so may change it.</param>
public sealed record DashboardDto(Guid Id, string Name, bool IsShared, Guid OwnerId, bool IsMine, IReadOnlyList<DashboardWidget> Widgets)
{
    public static DashboardDto From(Dashboard dashboard, Guid userId) =>
        new(dashboard.Id, dashboard.Name, dashboard.IsShared, dashboard.OwnerId, dashboard.OwnerId == userId, dashboard.ReadWidgets());
}
