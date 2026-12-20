using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.MarkItem;
using Pottmayer.Pandora.Modules.Radar.Application.Commands.SaveToNotes;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Queries.GetItems;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Radar.Presentation.Mcp;

/// <summary>The feed, as MCP tools.</summary>
[McpServerToolType]
public sealed class RadarItemTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "radar_list_items", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The feed, newest first: title, link, source, AI summary and scores. id is the item in its radar, used by the other item tools. "
        + "showHidden also returns what the filter or the thresholds hid.")]
    [RequiresPermission(RadarPermissions.Items.Read)]
    public async Task<IReadOnlyList<FeedItemDto>> ListAsync(
        Guid? radarId = null, Guid? sourceId = null, string? tag = null, bool unreadOnly = false, bool savedOnly = false, bool showHidden = false,
        int skip = 0, [Description("Up to 100.")] int take = 30,
        [Description("Only releases: github-releases items and items tagged release.")] bool releasesOnly = false, CancellationToken ct = default) =>
        (await sender.Send(new GetItemsQuery(new GetItemsInput(UserId, radarId, sourceId, tag, unreadOnly, savedOnly, showHidden, skip, take, releasesOnly)), ct)).Unwrap();

    [McpServerTool(Name = "radar_save_to_notes", OpenWorld = false, UseStructuredContent = true)]
    [Description("Puts an item (title, link, summary) in the user's Notes inbox and saves it in the radar. Saving it again writes nothing new.")]
    [RequiresPermission(RadarPermissions.Items.Update)]
    public async Task<SavedToNotesDto> SaveToNotesAsync(Guid itemId, CancellationToken ct = default) =>
        (await sender.Send(new SaveToNotesCommand(new SaveToNotesInput(UserId, itemId)), ct)).Unwrap();

    [McpServerTool(Name = "radar_set_feedback", OpenWorld = false, UseStructuredContent = true)]
    [Description("Thumbs up or down on an item (up, down, or none to clear). The AI reads the last ones to judge new items.")]
    [RequiresPermission(RadarPermissions.Items.Update)]
    public async Task<FeedItemDto> SetFeedbackAsync(Guid itemId, string feedback, CancellationToken ct = default) =>
        (await sender.Send(new MarkItemCommand(new MarkItemInput(UserId, itemId, feedback == "none" ? null : feedback, feedback == "none", null, null)), ct)).Unwrap();

    [McpServerTool(Name = "radar_save_item", OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves an item (kept past the retention period) or unsaves it; can also mark it read.")]
    [RequiresPermission(RadarPermissions.Items.Update)]
    public async Task<FeedItemDto> SaveAsync(Guid itemId, bool saved = true, bool? read = null, CancellationToken ct = default) =>
        (await sender.Send(new MarkItemCommand(new MarkItemInput(UserId, itemId, null, false, saved, read)), ct)).Unwrap();
}
