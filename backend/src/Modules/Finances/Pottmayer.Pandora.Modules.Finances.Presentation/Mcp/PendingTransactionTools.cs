using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ApprovePendingTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ApprovePendingTransactionBatch;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.BulkUpdatePendingTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreatePendingExpense;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateTransferFromPending;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.LinkPendingTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RejectPendingTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdatePendingTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetPendingTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's inbox of pending transactions awaiting review, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class PendingTransactionTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_pending_transactions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the pending transactions awaiting review, with filters and paging.")]
    [RequiresPermission(FinancesPermissions.Pending.Read)]
    public async Task<IReadOnlyList<PendingTransactionDto>> ListAsync(
        [Description("Where they came from; null for all.")] string? source = null, Guid? accountId = null, Guid? cardId = null,
        DateOnly? from = null, DateOnly? to = null, int skip = 0, int take = 50, CancellationToken ct = default) =>
        (await sender.Send(new GetPendingTransactionsQuery(new GetPendingTransactionsInput(
            UserId, new PendingTransactionFilter(source, accountId, cardId, from, to, skip, take))), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_pending_expense", OpenWorld = false, UseStructuredContent = true)]
    [Description("Drops an expense in the inbox for the user to review, instead of recording it straight away.")]
    [RequiresPermission(FinancesPermissions.Pending.Create)]
    public async Task<PendingTransactionDto> CreateExpenseAsync(
        decimal amount, DateOnly occurredOn, string description, Guid? accountId = null, Guid? cardId = null, CancellationToken ct = default) =>
        (await sender.Send(new CreatePendingExpenseCommand(new CreatePendingExpenseInput(UserId, accountId, cardId, amount, occurredOn, description)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_pending_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a pending transaction's fields before approval; send every field.")]
    [RequiresPermission(FinancesPermissions.Pending.Update)]
    public async Task<PendingTransactionDto> UpdateAsync(
        Guid id, [Description("income, expense, refund, adjustment, yield, investment-contribution or investment-redemption (transfers have their own tool).")] string kind, decimal? amount, DateOnly occurredOn, string description,
        string? payee = null, string? notes = null, Guid? systemCategoryId = null, Guid? userCategoryId = null,
        [Description("The card statement it should land on.")] Guid? suggestedStatementId = null,
        [Description("New account (typed or receipt suggestions only); give this or cardId, or neither to keep it.")] Guid? accountId = null,
        [Description("New card (typed or receipt suggestions only).")] Guid? cardId = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdatePendingTransactionCommand(new UpdatePendingTransactionInput(
            UserId, id, kind, amount, occurredOn, description, payee, notes, systemCategoryId, userCategoryId, suggestedStatementId,
            accountId, cardId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_bulk_update_pending_transactions", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Applies the same fields to several pending transactions at once (e.g. one category for all); fields left null are kept. All or nothing.")]
    [RequiresPermission(FinancesPermissions.Pending.Update)]
    public async Task<IReadOnlyList<PendingTransactionDto>> BulkUpdateAsync(
        IReadOnlyList<Guid> ids, string? description = null, string? payee = null, string? notes = null,
        [Description("Replaces the category; give this or userCategoryId.")] Guid? systemCategoryId = null,
        Guid? userCategoryId = null, CancellationToken ct = default) =>
        (await sender.Send(new BulkUpdatePendingTransactionsCommand(new BulkUpdatePendingTransactionsInput(
            UserId, ids, description, payee, notes, systemCategoryId, userCategoryId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_approve_pending_transaction", OpenWorld = false, UseStructuredContent = true)]
    [Description("Approves a pending transaction, recording it in the ledger.")]
    [RequiresPermission(FinancesPermissions.Pending.Approve)]
    public async Task<TransactionDto> ApproveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ApprovePendingTransactionCommand(new ApprovePendingTransactionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_approve_pending_transactions", OpenWorld = false, UseStructuredContent = true)]
    [Description("Approves several pending transactions at once; answers how many were approved.")]
    [RequiresPermission(FinancesPermissions.Pending.Approve)]
    public async Task<int> ApproveBatchAsync(IReadOnlyList<Guid> ids, CancellationToken ct = default) =>
        (await sender.Send(new ApprovePendingTransactionBatchCommand(new ApprovePendingTransactionBatchInput(UserId, ids)), ct)).Unwrap();

    [McpServerTool(Name = "finances_reject_pending_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Rejects a pending transaction; nothing is recorded.")]
    [RequiresPermission(FinancesPermissions.Pending.Reject)]
    public async Task<PendingTransactionDto> RejectAsync(Guid id, string? reason = null, CancellationToken ct = default) =>
        (await sender.Send(new RejectPendingTransactionCommand(new RejectPendingTransactionInput(UserId, id, reason)), ct)).Unwrap();

    [McpServerTool(Name = "finances_link_pending_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Resolves an imported or recurring pending transaction as a transaction already in the ledger; a recurring one also links that transaction to its recurrence.")]
    [RequiresPermission(FinancesPermissions.Pending.Approve)]
    public async Task<PendingTransactionDto> LinkAsync(Guid id, Guid transactionId, CancellationToken ct = default) =>
        (await sender.Send(new LinkPendingTransactionCommand(new LinkPendingTransactionInput(UserId, id, transactionId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_transfer_from_pending", OpenWorld = false, UseStructuredContent = true)]
    [Description("Approves two pending transactions (money out of one account, into another) as one transfer.")]
    [RequiresPermission(FinancesPermissions.Pending.Approve)]
    public async Task<IReadOnlyList<TransactionDto>> TransferAsync(
        Guid outflowPendingId, Guid inflowPendingId, string? description = null, DateOnly? occurredOn = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateTransferFromPendingCommand(new CreateTransferFromPendingInput(
            UserId, outflowPendingId, inflowPendingId, description, occurredOn)), ct)).Unwrap();
}
