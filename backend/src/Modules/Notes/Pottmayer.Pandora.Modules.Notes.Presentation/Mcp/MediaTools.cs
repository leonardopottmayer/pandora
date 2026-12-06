using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.ManageMedia;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetMedia;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

/// <summary>The user's media library (images and files used in pages), as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class MediaTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "notes_list_media", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists media files, optionally of one folder, of a kind or matching a search.")]
    [RequiresPermission(NotesPermissions.Media.Read)]
    public async Task<IReadOnlyList<MediaItemDto>> ListAsync(
        Guid? folderId = null, [Description("Only files in no folder.")] bool unsorted = false, [Description("image, video or file.")] string? kind = null,
        string? search = null, [Description("Only files no page uses.")] bool unused = false, CancellationToken ct = default) =>
        (await sender.Send(new ListMediaQuery(new ListMediaInput(UserId, folderId, unsorted, kind, search, unused)), ct)).Unwrap();

    [McpServerTool(Name = "notes_list_media_usages", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The pages that use a media file.")]
    [RequiresPermission(NotesPermissions.Media.Read)]
    public async Task<IReadOnlyList<MediaUsageDto>> UsagesAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetMediaUsagesQuery(new GetMediaUsagesInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "notes_rename_media", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a media file.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    public async Task<MediaItemDto> RenameAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaCommand(new ChangeMediaInput(UserId, id, new MediaChange.Rename(name))), ct)).Unwrap();

    [McpServerTool(Name = "notes_move_media", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a media file into a folder; null for no folder.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    public async Task<MediaItemDto> MoveAsync(Guid id, Guid? folderId, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaCommand(new ChangeMediaInput(UserId, id, new MediaChange.Move(folderId))), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_media", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a media file.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    [RequiresPermission(NotesPermissions.Media.Delete)]
    public async Task<MediaItemDto> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaCommand(new ChangeMediaInput(UserId, id, new MediaChange.Delete())), ct)).Unwrap();

    [McpServerTool(Name = "notes_list_media_folders", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the folders of the media library.")]
    [RequiresPermission(NotesPermissions.Media.Read)]
    public async Task<MediaFoldersDto> ListFoldersAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetMediaFoldersQuery(new GetMediaFoldersInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_create_media_folder", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a folder in the media library.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    public async Task<MediaFolderDto> CreateFolderAsync(string name, Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaFolderCommand(new ChangeMediaFolderInput(UserId, null, new FolderChange.Create(name, parentId))), ct)).Unwrap();

    [McpServerTool(Name = "notes_rename_media_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a media folder.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    public async Task<MediaFolderDto> RenameFolderAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaFolderCommand(new ChangeMediaFolderInput(UserId, id, new FolderChange.Rename(name))), ct)).Unwrap();

    [McpServerTool(Name = "notes_move_media_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a media folder under another; null for the top.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    public async Task<MediaFolderDto> MoveFolderAsync(Guid id, Guid? parentId, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaFolderCommand(new ChangeMediaFolderInput(UserId, id, new FolderChange.Move(parentId))), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_media_folder", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a media folder.")]
    [RequiresPermission(NotesPermissions.Media.Update)]
    [RequiresPermission(NotesPermissions.Media.Delete)]
    public async Task<MediaFolderDto> DeleteFolderAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ChangeMediaFolderCommand(new ChangeMediaFolderInput(UserId, id, new FolderChange.Delete())), ct)).Unwrap();
}
