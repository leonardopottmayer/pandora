using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Projects.Domain.Errors;
using Pottmayer.Pandora.Modules.Projects.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.UpdateDashboard;

public sealed class UpdateDashboardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<UpdateDashboardCommand, DashboardDto>
{
    protected override async Task<Result<DashboardDto>> HandleAsync(UpdateDashboardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<DashboardDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var dashboards = ctx.AcquireRepository<IDashboardRepository>();
            if (await dashboards.FindVisibleAsync(project.Id, input.UserId, input.Id, token) is not { } dashboard)
                return Result<DashboardDto>.Failure([DashboardErrors.NotFound]);
            if (dashboard.OwnerId != input.UserId) return Result<DashboardDto>.Failure([ProjectErrors.Forbidden]);
            if (await DashboardRules.CheckAsync(ctx, project, input.UserId, input.IsShared, input.Widgets, token) is { } invalid)
                return Result<DashboardDto>.Failure([invalid]);
            if (dashboard.Edit(input.Name, input.IsShared, input.Widgets, timeProvider) is { } error) return Result<DashboardDto>.Failure([error]);
            if (await dashboards.NameTakenAsync(project.Id, input.UserId, dashboard.Name, dashboard.Id, token))
                return Result<DashboardDto>.Failure([DashboardErrors.NameTaken]);

            await dashboards.UpdateAsync(dashboard, token);
            return Result<DashboardDto>.Success(DashboardDto.From(dashboard, input.UserId));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
