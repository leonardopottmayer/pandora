using Pottmayer.Tars.FeatureFlags.Abstractions;

namespace Pottmayer.Pandora.Modules.Radar.Application.Services;

/// <summary>Whether a Radar flag is on, for the jobs (no request to gate). Flags are global.</summary>
public sealed class RadarFlags(IFeatureFlags flags)
{
    public async Task<bool> IsOnAsync(string key, CancellationToken ct) =>
        (await flags.GetAllAsync(ct)).FirstOrDefault(s => s.Definition.Key == key) is { Enabled: true };
}
