using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchDueSources;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;

/// <summary>The fetch job: once a minute, every source whose interval has passed is fetched, deduplicated and filtered.</summary>
public sealed class RadarFetchBackgroundService(IServiceProvider serviceProvider, TimeProvider timeProvider, ILogger<RadarFetchBackgroundService> logger)
    : RadarTickService(serviceProvider, timeProvider, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(1);

    protected override string Done => "new items";

    protected override ValueTask<Result<int>> TickAsync(ISender sender, CancellationToken ct) =>
        sender.Send(new FetchDueSourcesCommand(new FetchDueSourcesInput()), ct);
}
