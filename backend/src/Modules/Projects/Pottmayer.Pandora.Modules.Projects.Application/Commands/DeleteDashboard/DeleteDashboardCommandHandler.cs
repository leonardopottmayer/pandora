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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DeleteDashboard;

public sealed class DeleteDashboardCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DeleteDashboardCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteDashboardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<bool>.Failure([.. access.Errors]);
            var project = access.Value!;
            var dashboards = ctx.AcquireRepository<IDashboardRepository>();
            if (await dashboards.FindVisibleAsync(project.Id, input.UserId, input.Id, token) is not { } dashboard)
                return Result<bool>.Failure([DashboardErrors.NotFound]);
            if (dashboard.OwnerId != input.UserId && project.RoleOf(input.UserId)?.Includes(ProjectRole.Admin) != true)
                return Result<bool>.Failure([ProjectErrors.Forbidden]);

            await dashboards.RemoveAsync(dashboard, token);
            return Result<bool>.Success(true);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value);
    }
}
