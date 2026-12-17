using OpenFeature;
using OpenFeature.Model;
using Pottmayer.Pandora.Modules.Admin.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.FeatureFlags.Abstractions;

namespace Pottmayer.Pandora.Modules.Admin.Application.Queries.EvaluateFlags;

public sealed class EvaluateFlagsQueryHandler(IFeatureFlagCatalog catalog, IFeatureClient client)
    : QueryHandlerBase<EvaluateFlagsQuery, IReadOnlyList<FlagEvaluationDto>>
{
    protected override async Task<Result<IReadOnlyList<FlagEvaluationDto>>> HandleAsync(EvaluateFlagsQuery request, CancellationToken ct)
    {
        // The targeting key is the user, so a provider with per-user rules would get it; the Tars provider is global.
        var context = EvaluationContext.Builder().SetTargetingKey(request.Input.UserId.ToString()).Build();
        var flags = new List<FlagEvaluationDto>(catalog.Definitions.Count);
        foreach (var definition in catalog.Definitions)
        {
            var details = await client.GetBooleanDetailsAsync(definition.Key, false, context, cancellationToken: ct);
            flags.Add(new FlagEvaluationDto(definition.Key, details.Value, details.Reason, details.Variant));
        }
        return Ok(flags);
    }
}
