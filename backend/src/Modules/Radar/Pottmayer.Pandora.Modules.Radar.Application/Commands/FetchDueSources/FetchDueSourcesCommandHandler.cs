using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Radar.Application.Fetching;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchDueSources;

public sealed class FetchDueSourcesCommandHandler(IUnitOfWorkFactory factory, SourceFetcher fetcher, TimeProvider timeProvider)
    : CommandHandlerBase<FetchDueSourcesCommand, int>
{
    /// <summary>Sources per tick; the rest wait a minute, so one slow tick never piles up.</summary>
    private const int BatchSize = 30;

    /// <summary>Topics per tick: each runs several searches.</summary>
    private const int TopicBatchSize = 5;

    protected override async Task<Result<int>> HandleAsync(FetchDueSourcesCommand request, CancellationToken ct)
    {
        var due = await factory.ExecuteAsync(RadarModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ISourceRepository>().ListDueAsync(timeProvider.GetUtcNow(), BatchSize, token), cancellationToken: ct);

        var added = 0;
        foreach (var source in due) added += await fetcher.FetchAsync(source, ct);

        var dueTopics = await factory.ExecuteAsync(RadarModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ITopicRepository>().ListDueAsync(timeProvider.GetUtcNow(), TopicBatchSize, token), cancellationToken: ct);
        foreach (var topic in dueTopics) added += await fetcher.FetchAsync(topic, ct);
        return Ok(added);
    }
}
