using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>
/// A Medium profile (<c>@user</c>), publication or tag, through <c>medium.com/feed/...</c>. The feed usually
/// carries the post's body, so the quality step reads it without opening the page.
/// </summary>
internal sealed class MediumPlugin(HttpClient http) : FeedPlugin(http)
{
    public override string Key => "medium";

    public override IReadOnlyList<PluginField> Fields { get; } = [new("url", "radar.fields.mediumUrl", "text", true)];

    public override bool Recognizes(string input) =>
        input.Contains("medium.com", StringComparison.OrdinalIgnoreCase);

    public override Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default) =>
        FeedPath(Value(values, "url")) is { } path
            ? ResolveFeedAsync($"https://medium.com/feed/{path}", path, "https://medium.com/favicon.ico", ct)
            : Task.FromResult(Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]));

    /// <summary><c>@user</c>, <c>tag/dotnet</c> or <c>publication</c> from a URL, <c>@user</c> or a bare tag path.</summary>
    internal static string? FeedPath(string input)
    {
        if (input.StartsWith('@')) return input.Split('/')[0];
        if (AsUri(input) is not { } uri) return null;

        // user.medium.com is the profile @user.
        var host = uri.Host.ToLowerInvariant();
        if (host.EndsWith(".medium.com", StringComparison.Ordinal) && host != "www.medium.com") return "@" + host[..^".medium.com".Length];
        if (host is not ("medium.com" or "www.medium.com")) return null;

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries).Where(s => s != "feed").ToArray();
        if (segments.Length == 0) return null;
        if (segments[0] == "tag" && segments.Length > 1) return $"tag/{segments[1]}";
        return segments[0];
    }
}
