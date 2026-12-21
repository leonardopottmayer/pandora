using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Scoring;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;

public sealed class ScoreItemsCommandHandler(ItemScorer scorer, RadarFlags flags, IOptions<RadarOptions> options)
    : CommandHandlerBase<ScoreItemsCommand, int>
{
    /// <summary>Quality calls per tick: one item each, so a tick stays short.</summary>
    private const int QualityPerTick = 10;

    protected override async Task<Result<int>> HandleAsync(ScoreItemsCommand request, CancellationToken ct)
    {
        if (!await flags.IsOnAsync(RadarFeatures.Ai, ct)) return Ok(0);

        var calls = await scorer.ScoreRelevanceAsync(options.Value.Ai.BatchSize, ct);
        calls += await scorer.ScoreQualityAsync(QualityPerTick, ct);
        return Ok(calls);
    }
}
