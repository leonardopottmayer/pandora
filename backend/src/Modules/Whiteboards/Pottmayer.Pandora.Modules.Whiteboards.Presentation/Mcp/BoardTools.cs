using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Whiteboards.Abstractions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Dtos;
using ModelContextProtocol.Protocol;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.AddLibraryImage;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.CreateBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.DeleteTemplate;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RenameTemplate;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.RestoreBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveAsTemplate;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SaveBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Commands.SetBoardArchived;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoard;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardPicture;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoards;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersion;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetBoardVersions;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackItems;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPacks;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetPackTemplates;
using Pottmayer.Pandora.Modules.Whiteboards.Application.Queries.GetTemplates;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Whiteboards.Presentation.Mcp;

/// <summary>The user's whiteboards, their history, templates and packs, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class BoardTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "whiteboards_list_boards", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's whiteboards, the last edited first; archived ones only when archived is true.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IReadOnlyList<BoardSummaryDto>> ListAsync(bool archived = false, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardsQuery(new GetBoardsInput(UserId, archived)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_get_board", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads a whiteboard with its whole document: every item in the document's format and the board's settings. Read pandora_guide(\"whiteboards\") before changing it.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<BoardDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardQuery(new GetBoardInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_create_board", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a whiteboard, empty or as a copy of a template: one of the user's (templateId from whiteboards_list_templates) or one from a pack (packTemplate, as er.database-model, from whiteboards_list_pack_templates); in folderId (whiteboards_list_folders) or at the root.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Create)]
    public async Task<BoardDto> CreateAsync(string name, Guid? templateId = null, string? packTemplate = null, Guid? folderId = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateBoardCommand(new CreateBoardInput(UserId, name, templateId, packTemplate, folderId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_add_library_image", OpenWorld = false, UseStructuredContent = true)]
    [Description("Makes an image already in the library (files_list_library_files) available to boards, without copying it. Returns the image id to put in an image item (data.image) and its size.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardImageDto> AddLibraryImageAsync(Guid libraryFileId, Guid? boardId = null, CancellationToken ct = default) =>
        (await sender.Send(new AddLibraryImageCommand(new AddLibraryImageInput(UserId, boardId, libraryFileId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_rename_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames a whiteboard.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> RenameAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new RenameBoardCommand(new RenameBoardInput(UserId, id, name)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_archive_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a whiteboard: it leaves the list and keeps everything drawn on it.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, true)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_unarchive_board", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived whiteboard back to the list.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardSummaryDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetBoardArchivedCommand(new SetBoardArchivedInput(UserId, id, false)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_board", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a whiteboard, its history and its picture for good. Prefer whiteboards_archive_board to keep it.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteBoardCommand(new DeleteBoardInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_list_versions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a board's earlier states, newest first, 100 at a time (before: a number, for the next page). source says why each was kept: edit (the web saved after 10 minutes without one), agent (before an agent's change, at most one a minute), restore (before a restore; restoredFrom names the version restored) or named (kept by hand). The 100 newest unnamed ones are kept, named ones always.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IReadOnlyList<BoardHistoryEntryDto>> ListVersionsAsync(Guid boardId, long? before = null, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardVersionsQuery(new GetBoardVersionsInput(UserId, boardId, before)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_get_version", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reads an earlier state of a board (number from whiteboards_list_versions) with its document.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<BoardHistoryVersionDto> GetVersionAsync(Guid boardId, long number, CancellationToken ct = default) =>
        (await sender.Send(new GetBoardVersionQuery(new GetBoardVersionInput(UserId, boardId, number)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_save_version", OpenWorld = false, UseStructuredContent = true)]
    [Description("Keeps the board's current state as a named version, kept for good.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardHistoryEntryDto> SaveVersionAsync(Guid boardId, string name, CancellationToken ct = default) =>
        (await sender.Send(new SaveBoardVersionCommand(new SaveBoardVersionInput(UserId, boardId, name)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_restore_version", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Makes an earlier state (number from whiteboards_list_versions) the board's document. The current state is kept first, so a restore can be taken back the same way. To undo an agent's changes, restore the newest version with source agent. Returns the board's new version.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Update)]
    public async Task<BoardVersionDto> RestoreVersionAsync(Guid boardId, long number, CancellationToken ct = default) =>
        (await sender.Send(new RestoreBoardVersionCommand(new RestoreBoardVersionInput(UserId, boardId, number, null)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_get_board_picture", ReadOnly = true, OpenWorld = false)]
    [Description("A picture of the board (PNG), to see how it looks; with frame, only the part that frame covers. It is the last one the web app took: the text says which document version it shows and the area it covers; when the board changed since, it may be out of date. Fails when the board was never opened in the web app.")]
    [RequiresPermission(WhiteboardsPermissions.Boards.Read)]
    public async Task<IEnumerable<ContentBlock>> GetPictureAsync(
        Guid id, [Description("A frame's item id: the picture is cut to it.")] string? frame = null, CancellationToken ct = default)
    {
        var picture = (await sender.Send(new GetBoardPictureQuery(new GetBoardPictureInput(UserId, id, frame)), ct)).Unwrap();
        var stale = picture.PictureVersion < picture.CurrentVersion
            ? $" The board is now at version {picture.CurrentVersion}: edits made since are not in it."
            : string.Empty;
        return
        [
            ImageContentBlock.FromBytes(picture.Content, "image/png"),
            new TextContentBlock
            {
                Text = $"Picture of document version {picture.PictureVersion}, taken {picture.TakenAt:u}, covering x={picture.X:0.#}, y={picture.Y:0.#}, w={picture.W:0.#}, h={picture.H:0.#} (board units).{stale}",
            },
        ];
    }

    [McpServerTool(Name = "whiteboards_list_templates", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the templates the user saved, with their documents; whiteboards_create_board starts a board from one.")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Read)]
    public async Task<IReadOnlyList<UserTemplateDto>> ListTemplatesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTemplatesQuery(new GetTemplatesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_list_pack_templates", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the templates that come in the packs the user may use (as a database model), with their documents; whiteboards_create_board starts a board from one by its template name.")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Read)]
    public async Task<IReadOnlyList<PackTemplateDto>> ListPackTemplatesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetPackTemplatesQuery(new GetPackTemplatesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_save_as_template", OpenWorld = false, UseStructuredContent = true)]
    [Description("Copies a board into a new template of the user, named name (the board's when left out).")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Create)]
    public async Task<UserTemplateDto> SaveAsTemplateAsync(Guid boardId, string? name = null, CancellationToken ct = default) =>
        (await sender.Send(new SaveAsTemplateCommand(new SaveAsTemplateInput(UserId, boardId, name)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_rename_template", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames one of the user's templates.")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Update)]
    public async Task<UserTemplateDto> RenameTemplateAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new RenameTemplateCommand(new RenameTemplateInput(UserId, id, name)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_delete_template", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes one of the user's templates; boards made from it keep their own copy.")]
    [RequiresPermission(WhiteboardsPermissions.Templates.Delete)]
    public async Task<bool> DeleteTemplateAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTemplateCommand(new DeleteTemplateInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_list_packs", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the packs of shapes and icons the user may draw from (key, as basic, uml, lucide). A shape item names a pack shape in data.shape as key.name, as uml.class.")]
    [RequiresPermission(WhiteboardsPermissions.Packs.Read)]
    public async Task<IReadOnlyList<PackDto>> ListPacksAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetPacksQuery(new GetPacksInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "whiteboards_list_pack_items", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists a pack's items in order with their data: a shape's default size (w, h), its text sections and colors; a logo's brand color.")]
    [RequiresPermission(WhiteboardsPermissions.Packs.Read)]
    public async Task<IReadOnlyList<PackItemDto>> ListPackItemsAsync(Guid packId, CancellationToken ct = default) =>
        (await sender.Send(new GetPackItemsQuery(new GetPackItemsInput(UserId, packId)), ct)).Unwrap();
}
