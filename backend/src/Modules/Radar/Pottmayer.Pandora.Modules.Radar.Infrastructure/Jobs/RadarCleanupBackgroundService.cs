using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.CleanupItems;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;

/// <summary>The cleanup job: once a day, retention.</summary>
public sealed class RadarCleanupBackgroundService(IServiceProvider serviceProvider, TimeProvider timeProvider, ILogger<RadarCleanupBackgroundService> logger)
    : RadarTickService(serviceProvider, timeProvider, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromDays(1);

    protected override string Done => "rows";

    protected override ValueTask<Result<int>> TickAsync(ISender sender, CancellationToken ct) =>
        sender.Send(new CleanupItemsCommand(new CleanupItemsInput()), ct);
}
