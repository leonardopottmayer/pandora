using System.ComponentModel;
using Microsoft.AspNetCore.Http;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Files.Abstractions;
using Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeLibraryFolder;
using Pottmayer.Pandora.Modules.Files.Application.Commands.ChangeTag;
using Pottmayer.Pandora.Modules.Files.Application.Commands.CreateUploadLink;
using Pottmayer.Pandora.Modules.Files.Application.Commands.DeleteLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Dtos;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryFile;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetLibraryTree;
using Pottmayer.Pandora.Modules.Files.Application.Queries.GetTags;
using Pottmayer.Pandora.Modules.Files.Application.Queries.ListLibraryFiles;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Files.Presentation.Mcp;

/// <summary>The library (files Pandora keeps, in folders, with tags), as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class LibraryTools(
    ISender sender, IUserContextAccessor<UserData> userContextAccessor, IHttpContextAccessor httpContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "files_list_library_files", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists library files, newest first: of one folder, of the root, or (neither) of every folder; narrowed by name, category, tags (all of them) or unused.")]
    [RequiresPermission(FilesPermissions.Library.Read)]
    public async Task<PageDto<LibraryFileDto>> ListFilesAsync(
        Guid? folderId = null, [Description("Only files in no folder.")] bool root = false, string? search = null,
        [Description("image, document, video, audio, ebook, archive, code or other.")] string? category = null,
        IReadOnlyList<Guid>? tagIds = null, [Description("Only files no module uses.")] bool unused = false,
        int skip = 0, int take = 50, CancellationToken ct = default) =>
        (await sender.Send(new ListLibraryFilesQuery(new ListLibraryFilesInput(
            UserId, folderId, root, search, category, tagIds, unused, skip, take)), ct)).Unwrap();

    [McpServerTool(Name = "files_get_library_file", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A library file with its tags, original name and where it is used.")]
    [RequiresPermission(FilesPermissions.Library.Read)]
    public async Task<LibraryFileDetailDto> GetFileAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetLibraryFileQuery(new GetLibraryFileInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "files_update_library_file", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a library file, moves it (folderId, or toRoot) and/or sets its tags (the full list). Fields left out stay.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<LibraryFileDto> UpdateFileAsync(
        Guid id, string? name = null, Guid? folderId = null, bool toRoot = false, IReadOnlyList<Guid>? tagIds = null, CancellationToken ct = default) =>
        (await sender.Send(new ChangeLibraryFileCommand(new ChangeLibraryFileInput(UserId, id, name, folderId, toRoot, tagIds)), ct)).Unwrap();

    [McpServerTool(Name = "files_delete_library_file", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a library file for good. Refused while a module uses it.")]
    [RequiresPermission(FilesPermissions.Library.Delete)]
    public async Task<bool> DeleteFileAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteLibraryFileCommand(new DeleteLibraryFileInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "files_list_library_folders", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The library's folders (flat, by parentId) with their file counts; module folders carry the module.")]
    [RequiresPermission(FilesPermissions.Library.Read)]
    public async Task<LibraryTreeDto> ListFoldersAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetLibraryTreeQuery(new GetLibraryTreeInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "files_create_library_folder", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a library folder; parentId null for the top.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<LibraryFolderDto> CreateFolderAsync(string name, Guid? parentId = null, CancellationToken ct = default) =>
        (await sender.Send(new ChangeLibraryFolderCommand(new ChangeLibraryFolderInput(UserId, null, new LibraryFolderChange.Create(name, parentId))), ct)).Unwrap();

    [McpServerTool(Name = "files_rename_library_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a library folder.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<LibraryFolderDto> RenameFolderAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new ChangeLibraryFolderCommand(new ChangeLibraryFolderInput(UserId, id, new LibraryFolderChange.Rename(name))), ct)).Unwrap();

    [McpServerTool(Name = "files_move_library_folder", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a library folder under another; null for the top.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<LibraryFolderDto> MoveFolderAsync(Guid id, Guid? parentId, CancellationToken ct = default) =>
        (await sender.Send(new ChangeLibraryFolderCommand(new ChangeLibraryFolderInput(UserId, id, new LibraryFolderChange.Move(parentId))), ct)).Unwrap();

    [McpServerTool(Name = "files_delete_library_folder", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a library folder; its files and subfolders move up one level.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<LibraryFolderDto> DeleteFolderAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ChangeLibraryFolderCommand(new ChangeLibraryFolderInput(UserId, id, new LibraryFolderChange.Delete())), ct)).Unwrap();

    [McpServerTool(Name = "files_list_tags", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The user's library tags.")]
    [RequiresPermission(FilesPermissions.Library.Read)]
    public async Task<IReadOnlyList<TagDto>> ListTagsAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTagsQuery(new GetTagsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "files_save_tag", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a library tag (no id) or renames/recolors one. Names are unique regardless of case.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<TagDto> SaveTagAsync(string name, Guid? id = null, string? color = null, CancellationToken ct = default) =>
        (await sender.Send(new ChangeTagCommand(new ChangeTagInput(UserId, id, name, color)), ct)).Unwrap();

    [McpServerTool(Name = "files_create_upload_link", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a one-time link, valid for 15 minutes, to send ONE file to the library without passing its bytes through the model: "
        + "POST it as multipart/form-data with the file in the field 'file' (e.g. curl -F \"file=@receipt.pdf\" <url>). "
        + "The answer is the new library file; attach it with the modules' attach tools (finances_attach_library_file, "
        + "projects_attach_library_file, whiteboards_add_library_image). Up to 25 MB.")]
    [RequiresPermission(FilesPermissions.Library.Create)]
    public async Task<UploadLinkResult> CreateUploadLinkAsync(
        [Description("Library folder for the file; left out, the library's root.")] Guid? folderId = null, CancellationToken ct = default)
    {
        var link = (await sender.Send(new CreateUploadLinkCommand(new CreateUploadLinkInput(UserId, folderId)), ct)).Unwrap();
        var path = $"/api/v1/files/library/uploads/{link.Token}";
        // The server's own address as the agent reached it (forwarded headers already applied).
        var url = httpContextAccessor.HttpContext?.Request is { } r ? $"{r.Scheme}://{r.Host}{r.PathBase}{path}" : path;
        return new UploadLinkResult(url, link.ExpiresAt);
    }

    [McpServerTool(Name = "files_delete_tag", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a library tag; files lose it.")]
    [RequiresPermission(FilesPermissions.Library.Update)]
    public async Task<TagDto> DeleteTagAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ChangeTagCommand(new ChangeTagInput(UserId, id, null, null, Delete: true)), ct)).Unwrap();
}
