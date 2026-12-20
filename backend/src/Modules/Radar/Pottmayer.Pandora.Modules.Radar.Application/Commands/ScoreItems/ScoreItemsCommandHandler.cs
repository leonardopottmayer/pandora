using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Scoring;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.FeatureFlags.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.ScoreItems;

public sealed class ScoreItemsCommandHandler(ItemScorer scorer, IFeatureFlags flags, IOptions<RadarOptions> options)
    : CommandHandlerBase<ScoreItemsCommand, int>
{
    /// <summary>Quality calls per tick: one item each, so a tick stays short.</summary>
    private const int QualityPerTick = 10;

    protected override async Task<Result<int>> HandleAsync(ScoreItemsCommand request, CancellationToken ct)
    {
        var states = await flags.GetAllAsync(ct);
        if (states.FirstOrDefault(s => s.Definition.Key == RadarFeatures.Ai) is not { Enabled: true }) return Ok(0);

        var calls = await scorer.ScoreRelevanceAsync(options.Value.Ai.BatchSize, ct);
        calls += await scorer.ScoreQualityAsync(QualityPerTick, ct);
        return Ok(calls);
    }
}
