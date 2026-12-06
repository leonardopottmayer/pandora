using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateAccount;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteAccount;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetAccountArchived;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAccount;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAccount;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAccountBalance;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAccounts;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's accounts, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class AccountTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_accounts", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's accounts with their ids and currencies. Archived ones only when includeArchived is true.")]
    [RequiresPermission(FinancesPermissions.Accounts.Read)]
    public async Task<IReadOnlyList<AccountDto>> ListAsync(bool includeArchived = false, [Description("Only items carrying all these tag ids.")] IReadOnlyList<Guid>? tags = null, CancellationToken ct = default) =>
        (await sender.Send(new GetAccountsQuery(new GetAccountsInput(UserId, includeArchived, tags?.ToArray())), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_account", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One account's details.")]
    [RequiresPermission(FinancesPermissions.Accounts.Read)]
    public async Task<AccountDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetAccountQuery(new GetAccountInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_account_balance", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("An account's current balance.")]
    [RequiresPermission(FinancesPermissions.Accounts.Read)]
    public async Task<AccountBalanceDto> BalanceAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetAccountBalanceQuery(new GetAccountBalanceInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_account", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates an account.")]
    [RequiresPermission(FinancesPermissions.Accounts.Create)]
    public async Task<AccountDto> CreateAsync(
        string name, [Description("cash, checking, savings, international, crypto, investment, benefit or other.")] string type, [Description("ISO 4217 code (BRL, USD).")] string currency,
        string? institution = null, string? description = null, string? color = null, string? icon = null,
        int displayOrder = 0, [Description("The balance the account starts with, posted as an opening-balance transaction.")] decimal? openingBalance = null,
        [Description("The bank code (341 Itau, 260 Nubank, 077 Inter, 323 Mercado Pago, 085 Ailos); routes imports.")] string? bankCode = null,
        [Description("For a benefit account: food, meal or flexible.")] string? benefitWallet = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateAccountCommand(new CreateAccountInput(
            UserId, name, type, currency, institution, description, color, icon, displayOrder, openingBalance, bankCode, benefitWallet)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_account", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces an account's editable fields; send every field, read the current ones with finances_get_account. The currency cannot change.")]
    [RequiresPermission(FinancesPermissions.Accounts.Update)]
    public async Task<AccountDto> UpdateAsync(
        Guid id, string name, [Description("cash, checking, savings, international, crypto, investment, benefit or other.")] string type, string? institution = null, string? description = null,
        string? color = null, string? icon = null, int displayOrder = 0, string? bankCode = null, string? benefitWallet = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateAccountCommand(new UpdateAccountInput(
            UserId, id, name, type, institution, description, color, icon, displayOrder, bankCode, benefitWallet)), ct)).Unwrap();

    [McpServerTool(Name = "finances_archive_account", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives an account: it leaves the lists but keeps its history.")]
    [RequiresPermission(FinancesPermissions.Accounts.Update)]
    public async Task<AccountDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetAccountArchivedCommand(new SetAccountArchivedInput(UserId, id, Archived: true)), ct)).Unwrap();

    [McpServerTool(Name = "finances_unarchive_account", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived account back.")]
    [RequiresPermission(FinancesPermissions.Accounts.Update)]
    public async Task<AccountDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetAccountArchivedCommand(new SetAccountArchivedInput(UserId, id, Archived: false)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_account", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an account. Refused while it has transactions; archive it instead.")]
    [RequiresPermission(FinancesPermissions.Accounts.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAccountCommand(new DeleteAccountInput(UserId, id)), ct)).Unwrap();
}
