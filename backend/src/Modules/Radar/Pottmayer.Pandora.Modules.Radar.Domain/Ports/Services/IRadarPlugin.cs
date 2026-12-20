using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;

/// <summary>
/// A place Radar reads from (spec §3.1): one class per plugin, registered in DI and found by <see cref="Key"/>.
/// The fetch job and the follow dialog only talk to this contract.
/// </summary>
public interface IRadarPlugin
{
    /// <summary>The stored kind, with hyphens (<c>rss</c>, <c>github-releases</c>).</summary>
    string Key { get; }

    /// <summary>What the plugin produces; <see cref="PluginOutput.Item"/> for every plugin now (§3.4).</summary>
    PluginOutput Output => PluginOutput.Item;

    bool CanFollow { get; }

    bool CanSearch => false;

    /// <summary>The follow form; the first field takes what the user pastes.</summary>
    IReadOnlyList<PluginField> Fields { get; }

    /// <summary>Whether a pasted text looks like this plugin's (a YouTube URL, <c>owner/repo</c>); used to guess the plugin.</summary>
    bool Recognizes(string input);

    /// <summary>The form's values → the stored config, a display name and an icon, or a validation error.</summary>
    Task<Result<ResolvedSource>> ResolveAsync(IReadOnlyDictionary<string, string> values, CancellationToken ct = default);

    /// <summary>The items in the source now, with the state for the next conditional request. Throws when the source cannot be read.</summary>
    Task<FetchResult> FetchAsync(IReadOnlyDictionary<string, string> config, string? state, CancellationToken ct = default);

    /// <summary>Search plugins (§3.2, R4): the newest items for a topic's query. Throws when the search cannot run.</summary>
    Task<FetchResult> SearchAsync(string query, string? language, string? state, CancellationToken ct = default) =>
        throw new NotSupportedException($"{Key} cannot search.");
}

/// <summary>What a plugin produces (§3.4). A future kind (numbers from an API) gets its own storage.</summary>
public enum PluginOutput
{
    Item,
}

/// <param name="Type"><c>text</c>, <c>number</c>, <c>bool</c> or <c>select</c>.</param>
/// <param name="LabelKey">An i18n key the screen translates.</param>
public sealed record PluginField(
    string Key, string LabelKey, string Type, bool Required, IReadOnlyList<string>? Options = null, string? Default = null);

public sealed record ResolvedSource(IReadOnlyDictionary<string, string> Config, string Name, string? IconUrl);

/// <param name="State">Opaque to the caller (ETag, Last-Modified); handed back on the next fetch.</param>
public sealed record FetchResult(IReadOnlyList<FetchedItem> Items, string? State);

/// <param name="Excerpt">Plain text, cut.</param>
/// <param name="Content">The full text when the feed carries it.</param>
public sealed record FetchedItem(
    string ExternalId, string Url, string Title, string? Author, DateTimeOffset? PublishedAt, string? Excerpt, string? Content,
    string? ThumbnailUrl, ItemExtra Extra);

/// <summary>What only some plugins know about an item; stored as <c>extra</c>.</summary>
public sealed record ItemExtra(
    int? DurationSeconds = null, bool IsShort = false, bool IsLive = false, int? Points = null, int? Comments = null,
    bool MemberOnly = false, string? Language = null)
{
    public static readonly ItemExtra None = new();
}
