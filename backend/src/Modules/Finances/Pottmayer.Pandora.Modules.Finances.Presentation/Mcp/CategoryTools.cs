using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateUserCategory;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetUserCategoryActive;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateUserCategory;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetSystemCategories;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetUserCategories;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The transaction categories, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CategoryTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_system_categories", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the built-in categories every user shares.")]
    [RequiresPermission(FinancesPermissions.Categories.Read)]
    public async Task<IReadOnlyList<SystemCategoryDto>> ListSystemAsync([Description("expense or income; null for both.")] string? nature = null, bool includeInactive = false, CancellationToken ct = default) =>
        (await sender.Send(new GetSystemCategoriesQuery(new GetSystemCategoriesInput(nature, includeInactive)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_categories", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's own categories.")]
    [RequiresPermission(FinancesPermissions.Categories.Read)]
    public async Task<IReadOnlyList<UserCategoryDto>> ListAsync(bool includeInactive = false, CancellationToken ct = default) =>
        (await sender.Send(new GetUserCategoriesQuery(new GetUserCategoriesInput(UserId, includeInactive)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_category", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a category of the user's.")]
    [RequiresPermission(FinancesPermissions.Categories.Create)]
    public async Task<UserCategoryDto> CreateAsync(
        string name, [Description("expense or income.")] string nature, Guid? parentCategoryId = null,
        string? color = null, string? icon = null, int displayOrder = 0, CancellationToken ct = default) =>
        (await sender.Send(new CreateUserCategoryCommand(new CreateUserCategoryInput(UserId, name, nature, parentCategoryId, color, icon, displayOrder)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_category", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a category's name, color, icon and order.")]
    [RequiresPermission(FinancesPermissions.Categories.Update)]
    public async Task<UserCategoryDto> UpdateAsync(Guid id, string name, string? color = null, string? icon = null, int displayOrder = 0, CancellationToken ct = default) =>
        (await sender.Send(new UpdateUserCategoryCommand(new UpdateUserCategoryInput(UserId, id, name, color, icon, displayOrder)), ct)).Unwrap();

    [McpServerTool(Name = "finances_activate_category", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Turns a category back on.")]
    [RequiresPermission(FinancesPermissions.Categories.Update)]
    public async Task<UserCategoryDto> ActivateAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetUserCategoryActiveCommand(new SetUserCategoryActiveInput(UserId, id, Active: true)), ct)).Unwrap();

    [McpServerTool(Name = "finances_deactivate_category", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Turns a category off: it stays on past transactions but leaves the pickers.")]
    [RequiresPermission(FinancesPermissions.Categories.Update)]
    public async Task<UserCategoryDto> DeactivateAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetUserCategoryActiveCommand(new SetUserCategoryActiveInput(UserId, id, Active: false)), ct)).Unwrap();
}
