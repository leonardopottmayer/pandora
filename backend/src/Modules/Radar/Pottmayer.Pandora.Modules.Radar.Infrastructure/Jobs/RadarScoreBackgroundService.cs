using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;

/// <summary>The score job: every 2 minutes, relevance for new items and quality for the relevant ones.</summary>
public sealed class RadarScoreBackgroundService(IServiceProvider serviceProvider, TimeProvider timeProvider, ILogger<RadarScoreBackgroundService> logger)
    : RadarTickService(serviceProvider, timeProvider, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(2);

    protected override string Done => "AI calls";

    protected override ValueTask<Result<int>> TickAsync(ISender sender, CancellationToken ct) =>
        sender.Send(new ScoreItemsCommand(new ScoreItemsInput()), ct);
}
