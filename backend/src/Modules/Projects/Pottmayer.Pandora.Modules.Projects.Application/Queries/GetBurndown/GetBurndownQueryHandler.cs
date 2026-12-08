using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.GetBurndown;

public sealed class GetBurndownQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IEffectiveTimeZoneResolver zones)
    : QueryHandlerBase<GetBurndownQuery, BurndownDto>
{
    protected override async Task<Result<BurndownDto>> HandleAsync(GetBurndownQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (zone, today) = await QueryRunner.ClockAsync(zones, timeProvider, input.UserId, ct);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<BurndownDto>.Failure([.. access.Errors]);
            var reports = await ReportRunner.LoadAsync(ctx, access.Value!, input.UserId, zone, today, token);
            return reports.Burndown(input.IterationId, input.ReleaseId, input.Metric, input.Current);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
