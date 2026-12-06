using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SaveNotesPreferences;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SetTagColor;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetNotesPreferences;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetTags;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

/// <summary>The user's Notes tags and preferences, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class NotesSettingsTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "notes_list_tags", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the tags used on the user's pages.")]
    [RequiresPermission(NotesPermissions.Tags.Read)]
    public async Task<IReadOnlyList<TagDto>> ListTagsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTagsQuery(new GetTagsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_set_tag_color", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Sets a tag's color; null clears it.")]
    [RequiresPermission(NotesPermissions.Tags.Update)]
    public async Task<TagDto> SetTagColorAsync(Guid id, string? color, CancellationToken ct = default) =>
        (await sender.Send(new SetTagColorCommand(new SetTagColorInput(UserId, id, color)), ct)).Unwrap();

    [McpServerTool(Name = "notes_get_preferences", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's Notes preferences.")]
    [RequiresPermission(NotesPermissions.Preferences.Read)]
    public async Task<NotesPreferencesDto> GetPreferencesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetNotesPreferencesQuery(new GetNotesPreferencesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_update_preferences", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Saves the user's Notes preferences.")]
    [RequiresPermission(NotesPermissions.Preferences.Update)]
    [RequiresPermission(NotesPermissions.Pages.Read)]
    public async Task<NotesPreferencesDto> SavePreferencesAsync(
        [Description("The template page new daily notes start from; null for none.")] Guid? dailyTemplateId, CancellationToken ct = default) =>
        (await sender.Send(new SaveNotesPreferencesCommand(new SaveNotesPreferencesInput(UserId, dailyTemplateId)), ct)).Unwrap();
}
