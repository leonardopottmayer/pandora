using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

/// <summary>A GitHub repository's releases (<c>owner/repo</c>), through its <c>releases.atom</c>.</summary>
internal sealed partial class GitHubReleasesPlugin(HttpClient http) : FeedPlugin(http)
{
    public const string PluginKey = "github-releases";

    public override string Key => PluginKey;

    public override IReadOnlyList<PluginField> Fields { get; } = [new("repo", "radar.fields.repo", "text", true)];

    public override bool Recognizes(string input) => Repo(input) is not null;

    public override async Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default)
    {
        if (Repo(Value(values, "repo")) is not { } repo) return Result<ResolvedSource>.Failure([RadarErrors.CannotResolve]);
        var resolved = await ResolveFeedAsync($"https://github.com/{repo}/releases.atom", repo, $"https://github.com/{repo.Split('/')[0]}.png?size=64", ct);
        // The feed's title is "Release notes from repo"; the repository's name reads better.
        return resolved.IsSuccess ? Result<ResolvedSource>.Success(resolved.Value! with { Name = repo }) : resolved;
    }

    /// <summary><c>owner/repo</c> from itself or a github.com URL.</summary>
    internal static string? Repo(string input)
    {
        var path = input.Trim();
        if (AsUri(path) is { } uri)
        {
            if (uri.Host is not ("github.com" or "www.github.com")) return null;
            path = uri.AbsolutePath;
        }
        else if (path.Contains("://", StringComparison.Ordinal)) return null;
        // r/name and u/name are Reddit's.
        return OwnerRepo().Match(path.Trim('/')) is { Success: true } m && m.Groups[1].Value is not ("r" or "u")
            ? $"{m.Groups[1].Value}/{m.Groups[2].Value}"
            : null;
    }

    [GeneratedRegex(@"^([A-Za-z0-9-]{1,39})/([A-Za-z0-9._-]{1,100})(/.*)?$")]
    private static partial Regex OwnerRepo();
}
