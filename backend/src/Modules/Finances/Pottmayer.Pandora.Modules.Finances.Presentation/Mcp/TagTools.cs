using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateTag;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteTag;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetEntityTags;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateTag;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTags;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's tags, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class TagTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_tags", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's tags.")]
    [RequiresPermission(FinancesPermissions.Tags.Read)]
    public async Task<IReadOnlyList<TagDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetTagsQuery(new GetTagsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_tag", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a tag.")]
    [RequiresPermission(FinancesPermissions.Tags.Create)]
    public async Task<TagDto> CreateAsync(string name, string? color = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateTagCommand(new CreateTagInput(UserId, name, color)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_tag", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames or recolors a tag.")]
    [RequiresPermission(FinancesPermissions.Tags.Update)]
    public async Task<TagDto> UpdateAsync(Guid id, string name, string? color = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateTagCommand(new UpdateTagInput(UserId, id, name, color)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_tag", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a tag and removes it from everything it was on.")]
    [RequiresPermission(FinancesPermissions.Tags.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteTagCommand(new DeleteTagInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_set_tags", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces the tags on an item with exactly these.")]
    [RequiresPermission(FinancesPermissions.Tags.Assign)]
    public async Task<IReadOnlyList<TagDto>> SetAsync([Description("account, card, card-statement, transaction, recurring-transaction or pending-transaction.")] string entityType, Guid entityId, IReadOnlyList<Guid> tagIds, CancellationToken ct = default) =>
        (await sender.Send(new SetEntityTagsCommand(new SetEntityTagsInput(UserId, entityType, entityId, tagIds)), ct)).Unwrap();
}
