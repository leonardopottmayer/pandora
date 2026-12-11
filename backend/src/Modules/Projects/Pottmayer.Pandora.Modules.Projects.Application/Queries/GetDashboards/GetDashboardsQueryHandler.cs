using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboards;

public sealed class GetDashboardsQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetDashboardsQuery, IReadOnlyList<DashboardSummaryDto>>
{
    protected override async Task<Result<IReadOnlyList<DashboardSummaryDto>>> HandleAsync(GetDashboardsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<IReadOnlyList<DashboardSummaryDto>>.Failure([.. access.Errors]);
            var project = access.Value!;
            var dashboards = ctx.AcquireRepository<IDashboardRepository>();
            var list = await dashboards.ListVisibleAsync(project.Id, input.UserId, token);
            return Result<IReadOnlyList<DashboardSummaryDto>>.Success([.. list.Select(d => DashboardSummaryDto.From(d, input.UserId))]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
