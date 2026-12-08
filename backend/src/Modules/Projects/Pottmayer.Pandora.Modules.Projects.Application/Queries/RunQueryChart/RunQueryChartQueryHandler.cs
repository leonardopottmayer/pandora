using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Services;
using Pottmayer.Pandora.Modules.Projects.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Projects.Application.Queries.RunQueryChart;

public sealed class RunQueryChartQueryHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider, IEffectiveTimeZoneResolver zones)
    : QueryHandlerBase<RunQueryChartQuery, QueryChartDto>
{
    protected override async Task<Result<QueryChartDto>> HandleAsync(RunQueryChartQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (zone, today) = await QueryRunner.ClockAsync(zones, timeProvider, input.UserId, ct);
        var result = await factory.ExecuteAsync(ProjectsModule.DatabaseKey, async (ctx, token) =>
        {
            var access = await ProjectAccess.RequireAsync(ctx, input.Key, input.UserId, ProjectRole.Reader, token);
            if (access.IsFailure) return Result<QueryChartDto>.Failure([.. access.Errors]);
            var reports = await ReportRunner.LoadAsync(ctx, access.Value!, input.UserId, zone, today, token);
            return await reports.QueryChartAsync(input.SavedQueryId, input.Query, input.Text, input.Chart, input.GroupBy, input.SplitBy, input.Aggregate, input.From, input.To, token);
        }, cancellationToken: ct);

        return result.IsFailure ? Fail([.. result.Errors]) : Ok(result.Value!);
    }
}
