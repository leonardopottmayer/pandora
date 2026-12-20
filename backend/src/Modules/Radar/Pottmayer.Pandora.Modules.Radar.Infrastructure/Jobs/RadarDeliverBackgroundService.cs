using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeliverItems;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;

/// <summary>The deliver job: every 2 minutes, now items ready to go and the digests whose time came.</summary>
public sealed class RadarDeliverBackgroundService(IServiceProvider serviceProvider, TimeProvider timeProvider, ILogger<RadarDeliverBackgroundService> logger)
    : RadarTickService(serviceProvider, timeProvider, logger)
{
    protected override TimeSpan Interval => TimeSpan.FromMinutes(2);

    protected override string Done => "notifications";

    protected override ValueTask<Result<int>> TickAsync(ISender sender, CancellationToken ct) =>
        sender.Send(new DeliverItemsCommand(new DeliverItemsInput()), ct);
}
