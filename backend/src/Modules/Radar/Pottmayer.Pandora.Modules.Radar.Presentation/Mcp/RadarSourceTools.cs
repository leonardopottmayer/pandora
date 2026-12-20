using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.FollowSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UnfollowSource;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateSource;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetPlugins;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetSources;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Mcp;

/// <summary>The sources a radar follows, as MCP tools.</summary>
[McpServerToolType]
public sealed class RadarSourceTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Delivery = "delivery: now (a notice at once), digest (the radar's digest, the default) or feed (only in the feed).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "radar_list_plugins", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The plugins a source can use (rss, youtube, medium, github-releases, reddit, ...) with their form fields.")]
    [RequiresPermission(RadarPermissions.Sources.Read)]
    public async Task<IReadOnlyList<PluginDto>> ListPluginsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetPluginsQuery(new GetPluginsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_list_sources", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The sources the user follows, of one radar or all, with their status, last fetch and last error.")]
    [RequiresPermission(RadarPermissions.Sources.Read)]
    public async Task<IReadOnlyList<SourceDto>> ListAsync(Guid? radarId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetSourcesQuery(new GetSourcesInput(UserId, radarId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_follow", OpenWorld = true, UseStructuredContent = true)]
    [Description("Follows a source in a radar and fetches it once. address: a feed or site URL, a YouTube channel URL or @handle, a Medium "
        + "profile, publication or tag URL, owner/repo for GitHub releases, or r/name for Reddit. plugin: null to guess from the address. " + Delivery)]
    [RequiresPermission(RadarPermissions.Sources.Create)]
    public async Task<SourceDto> FollowAsync(
        Guid radarId, string address, string? plugin = null, string delivery = "digest",
        [Description("Minutes between fetches, 15 to 1440.")] int intervalMinutes = 60,
        [Description("Drop YouTube Shorts.")] bool noShorts = false, [Description("Drop live streams.")] bool noLives = false,
        CancellationToken ct = default)
    {
        var resolved = (await sender.Send(new Application.Commands.ResolveSource.ResolveSourceCommand(
            new Application.Commands.ResolveSource.ResolveSourceInput(UserId, plugin, new Dictionary<string, string> { ["input"] = address })), ct)).Unwrap();
        return (await sender.Send(new FollowSourceCommand(new FollowSourceInput(
            UserId, radarId, resolved.Plugin, resolved.Config, new SourceFilters(noShorts, noLives), delivery, intervalMinutes)), ct)).Unwrap();
    }

    [McpServerTool(Name = "radar_update_source", OpenWorld = false, UseStructuredContent = true)]
    [Description("Changes a source: name, radar, filters, delivery and interval, or pauses and resumes it. Send every field. " + Delivery)]
    [RequiresPermission(RadarPermissions.Sources.Update)]
    public async Task<SourceDto> UpdateAsync(
        Guid sourceId, Guid radarId, string name, string delivery, int intervalMinutes, bool paused, bool noShorts = false, bool noLives = false,
        int? minDurationSeconds = null, int? maxDurationSeconds = null, string[]? languages = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateSourceCommand(new UpdateSourceInput(
            UserId, sourceId, radarId, name, new SourceFilters(noShorts, noLives, minDurationSeconds, maxDurationSeconds, languages), delivery,
            intervalMinutes, paused)), ct)).Unwrap();

    [McpServerTool(Name = "radar_unfollow", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Stops following a source. The items it brought stay in the feed.")]
    [RequiresPermission(RadarPermissions.Sources.Delete)]
    public async Task<bool> UnfollowAsync(Guid sourceId, CancellationToken ct = default) =>
        (await sender.Send(new UnfollowSourceCommand(new UnfollowSourceInput(UserId, sourceId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_fetch_source", OpenWorld = true, UseStructuredContent = true)]
    [Description("Fetches a source now instead of waiting for its interval; returns how many new items it brought.")]
    [RequiresPermission(RadarPermissions.Sources.Update)]
    public async Task<int> FetchAsync(Guid sourceId, CancellationToken ct = default) =>
        (await sender.Send(new FetchSourceCommand(new FetchSourceInput(UserId, sourceId)), ct)).Unwrap();
}
