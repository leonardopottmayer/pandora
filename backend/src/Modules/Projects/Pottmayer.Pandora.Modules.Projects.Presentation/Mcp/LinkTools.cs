using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Projects.Abstractions;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.AddLink;
using Pottmayer.Pandora.Modules.Projects.Application.Commands.RemoveLink;
using Pottmayer.Pandora.Modules.Projects.Application.Dtos;
using Pottmayer.Pandora.Modules.Projects.Application.Queries.GetLinks;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Projects.Presentation.Mcp;

/// <summary>Links between items of a project (related, blocks, duplicates, predecessor) as MCP tools.</summary>
[McpServerToolType]
public sealed class LinkTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private const string KindHint =
        "related, blocks, duplicates or predecessor, read from the item (PAN-1 blocks PAN-2); blocked-by, duplicated-by and successor read the other way.";

    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "projects_list_links", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists an item's links in both directions; each has the stored kind, its direction and a label from this item (blocks, blocked by).")]
    [RequiresPermission(ProjectsPermissions.Items.Read)]
    public async Task<IReadOnlyList<ItemLinkDto>> ListAsync([Description("The item's key, such as PAN-12.")] string itemKey, CancellationToken ct = default) =>
        (await sender.Send(new GetLinksQuery(new GetLinksInput(UserId, itemKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_add_link", OpenWorld = false, UseStructuredContent = true)]
    [Description("Links an item to another item of the same project, with a history entry on the item. related is stored once, in either direction. Returns the item's links.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<IReadOnlyList<ItemLinkDto>> AddAsync(
        [Description("The item's key, such as PAN-12.")] string itemKey, [Description(KindHint)] string kind,
        [Description("The other item's key, such as PAN-7.")] string targetKey, CancellationToken ct = default) =>
        (await sender.Send(new AddLinkCommand(new AddLinkInput(UserId, itemKey, kind, targetKey)), ct)).Unwrap();

    [McpServerTool(Name = "projects_remove_link", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a link between two items, with a history entry on the item.")]
    [RequiresPermission(ProjectsPermissions.Items.Update)]
    public async Task<bool> RemoveAsync(
        [Description("The item's key, such as PAN-12.")] string itemKey, [Description(KindHint)] string kind,
        [Description("The other item's key, such as PAN-7.")] string targetKey, CancellationToken ct = default) =>
        (await sender.Send(new RemoveLinkCommand(new RemoveLinkInput(UserId, itemKey, kind, targetKey)), ct)).Unwrap();
}
