using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.PayStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReopenStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SettleStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCardStatements;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The statements of the user's credit cards, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class StatementTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_card_statements", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A card's statements, with status (open, closed, partially-paid, paid, overdue) and totals.")]
    [RequiresPermission(FinancesPermissions.Statements.Read)]
    public async Task<IReadOnlyList<CardStatementDto>> ListAsync(Guid cardId, CancellationToken ct = default) =>
        (await sender.Send(new GetCardStatementsQuery(new GetCardStatementsInput(UserId, cardId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_statement", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One statement with its transactions and payments.")]
    [RequiresPermission(FinancesPermissions.Statements.Read)]
    public async Task<CardStatementDetailDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetStatementQuery(new GetStatementInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_pay_statement", OpenWorld = false, UseStructuredContent = true)]
    [Description("Pays a statement (in full or in part) from an account, creating the payment transaction.")]
    [RequiresPermission(FinancesPermissions.Statements.Pay)]
    public async Task<CardStatementDto> PayAsync(
        Guid id, Guid accountId, decimal amount, [Description("The payment date; null is today.")] DateOnly? occurredOn = null,
        string? description = null, string? notes = null,
        [Description("Exchange rate when the account and the card have different currencies.")] decimal? fxRate = null, CancellationToken ct = default) =>
        (await sender.Send(new PayStatementCommand(new PayStatementInput(UserId, id, accountId, amount, occurredOn, description, notes, fxRate)), ct)).Unwrap();

    [McpServerTool(Name = "finances_settle_statement", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Marks a statement as paid without a payment transaction (paid outside Pandora).")]
    [RequiresPermission(FinancesPermissions.Statements.Pay)]
    public async Task<CardStatementDto> SettleAsync(Guid id, DateOnly? occurredOn = null, string? notes = null, CancellationToken ct = default) =>
        (await sender.Send(new SettleStatementCommand(new SettleStatementInput(UserId, id, occurredOn, notes)), ct)).Unwrap();

    [McpServerTool(Name = "finances_close_statement", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Closes an open statement before its closing day.")]
    [RequiresPermission(FinancesPermissions.Statements.Close)]
    public async Task<CardStatementDto> CloseAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new CloseStatementCommand(new CloseStatementInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_reopen_statement", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Reopens a closed statement, unless payments cover it (void them first).")]
    [RequiresPermission(FinancesPermissions.Statements.Close)]
    public async Task<CardStatementDto> ReopenAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ReopenStatementCommand(new ReopenStatementInput(UserId, id)), ct)).Unwrap();
}
