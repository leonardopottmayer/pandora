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

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetDashboard;

public sealed class GetDashboardQueryHandler(IUnitOfWorkFactory factory) : QueryHandlerBase<GetDashboardQuery, DashboardDto>
{
    protected override async Task<Result<DashboardDto>> HandleAsync(GetDashboardQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<DashboardDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var dashboards = ctx.AcquireRepository<IDashboardRepository>();
            return await dashboards.FindVisibleAsync(project.Id, input.UserId, input.Id, token) is { } dashboard
                ? Result<DashboardDto>.Success(DashboardDto.From(dashboard, input.UserId))
                : Result<DashboardDto>.Failure([DashboardErrors.NotFound]);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
