using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateTopic;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetTopics;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Mcp;

/// <summary>The searches (topics) in the user's radars, as MCP tools.</summary>
[McpServerToolType]
public sealed class RadarTopicTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string Settings =
        "query: what to search, as typed in a search box. plugins: search plugins from radar_list_plugins with canSearch "
        + "(youtube, reddit, google-news, hacker-news). language: optional, e.g. pt or en. delivery: now, digest (default) or feed. "
        + "intervalMinutes: 60 to 1440 (default 180).";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "radar_list_topics", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the searches (topics) of one radar or all, with their status and last error.")]
    [RequiresPermission(RadarPermissions.Sources.Read)]
    public async Task<IReadOnlyList<TopicDto>> ListAsync(Guid? radarId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetTopicsQuery(new GetTopicsInput(UserId, radarId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_create_topic", OpenWorld = false, UseStructuredContent = true)]
    [Description("Starts a search topic in a radar: the query runs in each plugin every interval and new results join the feed. " + Settings)]
    [RequiresPermission(RadarPermissions.Sources.Create)]
    public async Task<TopicDto> CreateAsync(
        Guid radarId, string query, string[] plugins, string? language = null, string delivery = "digest",
        int intervalMinutes = Topic.DefaultInterval, CancellationToken ct = default) =>
        (await sender.Send(new CreateTopicCommand(new CreateTopicInput(UserId,
            new TopicSettingsInput(radarId, query, language, plugins, null, delivery, intervalMinutes))), ct)).Unwrap();

    [McpServerTool(Name = "radar_update_topic", OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a topic's settings (send them all, as radar_list_topics returns them), or pauses and resumes it. " + Settings)]
    [RequiresPermission(RadarPermissions.Sources.Update)]
    public async Task<TopicDto> UpdateAsync(
        Guid topicId, Guid radarId, string query, string[] plugins, string? language, string delivery, int intervalMinutes, bool paused,
        CancellationToken ct = default) =>
        (await sender.Send(new UpdateTopicCommand(new UpdateTopicInput(UserId, topicId,
            new TopicSettingsInput(radarId, query, language, plugins, null, delivery, intervalMinutes, paused))), ct)).Unwrap();

    [McpServerTool(Name = "radar_delete_topic", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a search topic. The items it found stay in the feed.")]
    [RequiresPermission(RadarPermissions.Sources.Delete)]
    public async Task<bool> DeleteAsync(Guid topicId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTopicCommand(new DeleteTopicInput(UserId, topicId)), ct)).Unwrap();
}
