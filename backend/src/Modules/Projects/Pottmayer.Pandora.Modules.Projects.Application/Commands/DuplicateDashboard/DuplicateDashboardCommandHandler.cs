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

namespace Pottmayer.Pandora.Modules.Projects.Application.Commands.DuplicateDashboard;

public sealed class DuplicateDashboardCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<DuplicateDashboardCommand, DashboardDto>
{
    protected override async Task<Result<DashboardDto>> HandleAsync(DuplicateDashboardCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<DashboardDto>.Failure([.. access.Errors]);
            var project = access.Value!;
            var dashboards = ctx.AcquireRepository<IDashboardRepository>();
            if (await dashboards.FindVisibleAsync(project.Id, input.UserId, input.Id, token) is not { } source)
                return Result<DashboardDto>.Failure([DashboardErrors.NotFound]);
            var baseName = source.Name.Length > Dashboard.NameMaxLength - 12 ? source.Name[..(Dashboard.NameMaxLength - 12)] : source.Name;
            var name = $"{baseName} (copy)";
            for (var n = 2; await dashboards.NameTakenAsync(project.Id, input.UserId, name, null, token); n++) name = $"{baseName} (copy {n})";
            var copy = source.Duplicate(input.UserId, name, timeProvider);
            if (copy.IsFailure) return Result<DashboardDto>.Failure([.. copy.Errors]);

            await dashboards.AddAsync(copy.Value!, token);
            return Result<DashboardDto>.Success(DashboardDto.From(copy.Value!, input.UserId));
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
