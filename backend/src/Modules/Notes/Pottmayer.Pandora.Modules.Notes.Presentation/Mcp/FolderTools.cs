using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.CreateFolder;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.DeleteFolder;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.MoveFolder;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.UpdateFolder;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetFolders;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

/// <summary>The folders that group pages in a space, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class FolderTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "notes_list_folders", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's folders, optionally of one space.")]
    [RequiresPermission(NotesPermissions.Folders.Read)]
    public async Task<IReadOnlyList<FolderDto>> ListAsync(Guid? spaceId = null, CancellationToken ct = default) =>
        (await sender.Send(new GetFoldersQuery(new GetFoldersInput(UserId, spaceId)), ct)).Unwrap();

    [McpServerTool(Name = "notes_create_folder", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a folder in a space, or inside another folder.")]
    [RequiresPermission(NotesPermissions.Folders.Create)]
    public async Task<FolderDto> CreateAsync(
        string name, Guid? parentId = null, [Description("null uses the default space.")] Guid? spaceId = null,
        string? icon = null, string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateFolderCommand(new CreateFolderInput(UserId, name, parentId, spaceId, icon, description)), ct)).Unwrap();

    [McpServerTool(Name = "notes_update_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a folder's name, icon and description; send every field.")]
    [RequiresPermission(NotesPermissions.Folders.Update)]
    public async Task<FolderDto> UpdateAsync(Guid id, string name, string? icon = null, string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateFolderCommand(new UpdateFolderInput(UserId, id, name, icon, description)), ct)).Unwrap();

    [McpServerTool(Name = "notes_move_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a folder under another folder (null for the top of its space), at a position.")]
    [RequiresPermission(NotesPermissions.Folders.Update)]
    public async Task<FolderDto> MoveAsync(Guid id, Guid? parentId, int orderIndex = 0, CancellationToken ct = default) =>
        (await sender.Send(new MoveFolderCommand(new MoveFolderInput(UserId, id, parentId, orderIndex)), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_folder", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an empty folder.")]
    [RequiresPermission(NotesPermissions.Folders.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteFolderCommand(new DeleteFolderInput(UserId, id)), ct)).Unwrap();
}
