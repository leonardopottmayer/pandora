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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.CreateDashboard;

public sealed class CreateDashboardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateDashboardCommand, DashboardDto>
{
    protected override async Task<Result<DashboardDto>> HandleAsync(CreateDashboardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<DashboardDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var dashboards = ctx.AcquireRepository<IDashboardRepository>();
            var created = Dashboard.Create(project.Id, input.UserId, input.Name, input.IsShared, input.Widgets, timeProvider);
            if (created.IsFailure) return Result<DashboardDto>.Failure([.. created.Errors]);
            var dashboard = created.Value!;
            if (await DashboardRules.CheckAsync(ctx, project, input.UserId, dashboard.IsShared, dashboard.ReadWidgets(), token) is { } invalid)
                return Result<DashboardDto>.Failure([invalid]);
            if (await dashboards.NameTakenAsync(project.Id, input.UserId, dashboard.Name, null, token))
                return Result<DashboardDto>.Failure([DashboardErrors.NameTaken]);

            await dashboards.AddAsync(dashboard, token);
            return Result<DashboardDto>.Success(DashboardDto.From(dashboard, input.UserId));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
