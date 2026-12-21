using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateRadar;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteRadar;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.ImportYouTubeSubscriptions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateRadar;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetRadars;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.PreviewDigest;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Mcp;

/// <summary>The user's radars, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class RadarTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Settings =
        "interestProfile: free text the AI reads to judge relevance. mustHave: words that put an item in the digest whatever its score. "
        + "blocked: words that drop an item before any AI. minRelevance and minQuality: 0 to 100. digestFrequency: daily, weekly or off; "
        + "digestTime HH:mm in the user's zone; digestWeekday 0 = Sunday. groupStories: news grouped into stories.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "radar_list_radars", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's radars (e.g. Tech, News) with their interest profile, thresholds and digest settings.")]
    [RequiresPermission(RadarPermissions.Radars.Read)]
    public async Task<IReadOnlyList<RadarDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetRadarsQuery(new GetRadarsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_create_radar", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a radar. Left-out settings take the defaults (daily digest at 08:00, thresholds 60). " + Settings)]
    [RequiresPermission(RadarPermissions.Radars.Create)]
    public async Task<RadarDto> CreateAsync(
        string name, string? interestProfile = null, string[]? mustHave = null, string[]? blocked = null, int? minRelevance = null,
        int? minQuality = null, string? digestFrequency = null, TimeOnly? digestTime = null, short? digestWeekday = null,
        int? digestMaxItems = null, bool? groupStories = null, bool? briefing = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateRadarCommand(new CreateRadarInput(UserId, new RadarSettingsInput(
            name, null, null, interestProfile, mustHave, blocked, minRelevance, minQuality, groupStories, briefing, digestFrequency, digestTime,
            digestWeekday, digestMaxItems))), ct)).Unwrap();

    [McpServerTool(Name = "radar_update_radar", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a radar's settings: send every setting, as radar_list_radars returns them, with the changes. " + Settings)]
    [RequiresPermission(RadarPermissions.Radars.Update)]
    public async Task<RadarDto> UpdateAsync(
        Guid radarId, string name, string? icon, string? color, string? interestProfile, string[] mustHave, string[] blocked, int minRelevance,
        int minQuality, bool groupStories, bool briefing, string digestFrequency, TimeOnly digestTime, short digestWeekday, int digestMaxItems,
        int discoveryShare = 0, CancellationToken ct = default) =>
        (await sender.Send(new UpdateRadarCommand(new UpdateRadarInput(UserId, radarId, new RadarSettingsInput(
            name, icon, color, interestProfile, mustHave, blocked, minRelevance, minQuality, groupStories, briefing, digestFrequency, digestTime,
            digestWeekday, digestMaxItems, discoveryShare))), ct)).Unwrap();

    [McpServerTool(Name = "radar_delete_radar", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a radar: it leaves the lists and its sources stop being fetched.")]
    [RequiresPermission(RadarPermissions.Radars.Delete)]
    public async Task<bool> DeleteAsync(Guid radarId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteRadarCommand(new DeleteRadarInput(UserId, radarId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_import_youtube_subscriptions", OpenWorld = true, UseStructuredContent = true)]
    [Description("Follows in a radar every YouTube channel a Google account subscribes to. accountId is a Google account from "
        + "integrations_list_accounts with the youtube.readonly scope; the user grants it in the radar's Sources screen.")]
    [RequiresPermission(RadarPermissions.Sources.Create)]
    public async Task<ImportResultDto> ImportYouTubeAsync(
        Guid radarId, Guid accountId, [Description("now, digest or feed.")] string delivery = "digest", CancellationToken ct = default) =>
        (await sender.Send(new ImportYouTubeSubscriptionsCommand(new ImportYouTubeSubscriptionsInput(UserId, radarId, accountId, delivery)), ct)).Unwrap();

    [McpServerTool(Name = "radar_preview_digest", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The items a radar's digest would send now, best first, without sending anything: to check its settings.")]
    [RequiresPermission(RadarPermissions.Items.Read)]
    public async Task<IReadOnlyList<FeedItemDto>> PreviewDigestAsync(Guid radarId, CancellationToken ct = default) =>
        (await sender.Send(new PreviewDigestQuery(new PreviewDigestInput(UserId, radarId)), ct)).Unwrap();
}
