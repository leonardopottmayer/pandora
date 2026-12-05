using Pottmayer.Pandora.Modules.Finances.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Goals.Application.Services;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Goals.Application.Queries.GetSources;

public sealed class GetSourcesQueryHandler(GoalSourceFigures figures, IEffectiveTimeZoneResolver timeZones, TimeProvider timeProvider)
    : QueryHandlerBase<GetSourcesQuery, GoalSourceOptions>
{
    protected override async Task<Result<GoalSourceOptions>> HandleAsync(GetSourcesQuery request, CancellationToken ct)
    {
        var today = await timeZones.ResolveTodayAsync(request.Input.UserId, timeProvider.GetUtcNow(), ct);
        return Ok(await figures.OptionsAsync(request.Input.UserId, today, ct));
    }
}
