using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Notes.Abstractions;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.CreateSpace;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.DeleteSpace;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SetDefaultSpace;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.SetSpaceArchived;
using Pottmayer.Pandora.Modules.Notes.Application.Commands.UpdateSpace;
using Pottmayer.Pandora.Modules.Notes.Application.Queries.GetSpaces;
using Pottmayer.Pandora.Modules.Notes.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Notes.Presentation.Mcp;

/// <summary>The user's Notes spaces, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class SpaceTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "notes_list_spaces", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's spaces, the top level of Notes. Archived ones only when includeArchived is true.")]
    [RequiresPermission(NotesPermissions.Spaces.Read)]
    public async Task<IReadOnlyList<SpaceDto>> ListAsync(bool includeArchived = false, CancellationToken ct = default) =>
        (await sender.Send(new GetSpacesQuery(new GetSpacesInput(UserId, includeArchived)), ct)).Unwrap();

    [McpServerTool(Name = "notes_create_space", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a space.")]
    [RequiresPermission(NotesPermissions.Spaces.Create)]
    public async Task<SpaceDto> CreateAsync(string name, string? icon = null, string? color = null, string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateSpaceCommand(new CreateSpaceInput(UserId, name, icon, color, description)), ct)).Unwrap();

    [McpServerTool(Name = "notes_update_space", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a space's name, icon, color and description; send every field.")]
    [RequiresPermission(NotesPermissions.Spaces.Update)]
    public async Task<SpaceDto> UpdateAsync(Guid id, string name, string? icon = null, string? color = null, string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateSpaceCommand(new UpdateSpaceInput(UserId, id, name, icon, color, description)), ct)).Unwrap();

    [McpServerTool(Name = "notes_set_default_space", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Makes a space the one new pages go to by default.")]
    [RequiresPermission(NotesPermissions.Spaces.Update)]
    public async Task<SpaceDto> SetDefaultAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetDefaultSpaceCommand(new SetDefaultSpaceInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "notes_archive_space", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a space with its pages.")]
    [RequiresPermission(NotesPermissions.Spaces.Update)]
    public async Task<SpaceDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetSpaceArchivedCommand(new SetSpaceArchivedInput(UserId, id, Archived: true)), ct)).Unwrap();

    [McpServerTool(Name = "notes_unarchive_space", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived space back.")]
    [RequiresPermission(NotesPermissions.Spaces.Update)]
    public async Task<SpaceDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetSpaceArchivedCommand(new SetSpaceArchivedInput(UserId, id, Archived: false)), ct)).Unwrap();

    [McpServerTool(Name = "notes_delete_space", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an empty space.")]
    [RequiresPermission(NotesPermissions.Spaces.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteSpaceCommand(new DeleteSpaceInput(UserId, id)), ct)).Unwrap();
}
