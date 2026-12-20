namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

/// <summary>R5: the channels a Google account subscribes to, already as <c>youtube</c> source configs.</summary>
public interface IYouTubeSubscriptions
{
    /// <param name="accessToken">An OAuth token with the <c>youtube.readonly</c> scope.</param>
    Task<IReadOnlyList<ResolvedSource>> ListAsync(string accessToken, CancellationToken ct = default);
}
