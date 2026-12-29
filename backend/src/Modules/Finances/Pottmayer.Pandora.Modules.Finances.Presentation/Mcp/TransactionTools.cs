using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateTransfer;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.MoveTransactionToStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.PostTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReverseTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UnvoidTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.VoidTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's ledger transactions, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class TransactionTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_transactions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists transactions, newest first, with filters and paging.")]
    [RequiresPermission(FinancesPermissions.Transactions.Read)]
    public async Task<IReadOnlyList<TransactionDto>> ListAsync(
        Guid? accountId = null, DateOnly? from = null, DateOnly? to = null,
        [Description("A transaction kind, such as income, expense, transfer-in, transfer-out or refund.")] string? kind = null,
        [Description("pending, posted or void.")] string? status = null,
        Guid? systemCategoryId = null, Guid? userCategoryId = null,
        [Description("Text searched in the description, payee and notes.")] string? text = null,
        [Description("manual, import, recurrence, projection or reversal.")] string? origin = null,
        [Description("Only items carrying all these tag ids.")] IReadOnlyList<Guid>? tags = null, int skip = 0, int take = 50,
        [Description("Only transactions in any of these collection ids (finances_list_collections).")] IReadOnlyList<Guid>? collections = null, CancellationToken ct = default) =>
        (await sender.Send(new GetTransactionsQuery(new GetTransactionsInput(
            UserId, accountId, from, to, kind, status, systemCategoryId, userCategoryId, text, origin, tags?.ToArray(), skip, take, collections)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_transaction", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One transaction's details.")]
    [RequiresPermission(FinancesPermissions.Transactions.Read)]
    public async Task<TransactionDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetTransactionQuery(new GetTransactionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_transaction", OpenWorld = false, UseStructuredContent = true)]
    [Description("Records a transaction on an account or a card. A card purchase can be split in installments.")]
    [RequiresPermission(FinancesPermissions.Transactions.Create)]
    public async Task<TransactionDto> CreateAsync(
        [Description("income, expense, refund, adjustment, yield, investment-contribution or investment-redemption (transfers have their own tool).")] string kind, [Description("Positive amount in the currency of the account or card.")] decimal amount,
        DateOnly occurredOn, string description,
        [Description("The account; null when cardId is set.")] Guid? accountId = null,
        [Description("The card, for a card purchase or refund.")] Guid? cardId = null,
        [Description("A specific statement of the card, even a closed one; null picks it by date.")] Guid? cardStatementId = null,
        string? payee = null, string? notes = null,
        [Description("A built-in category id (finances_list_system_categories).")] Guid? systemCategoryId = null,
        [Description("One of the user's categories (finances_list_categories).")] Guid? userCategoryId = null,
        int installments = 1, Guid? cardNumberId = null,
        [Description("Collections to put it in (finances_list_collections); every installment goes in.")] IReadOnlyList<Guid>? collectionIds = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateTransactionCommand(new CreateTransactionInput(
            UserId, accountId, cardId, cardStatementId, kind, amount, occurredOn, description,
            payee, notes, systemCategoryId, userCategoryId, installments, cardNumberId, collectionIds)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_transfer", OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves money between two of the user's accounts, creating the transfer-out and transfer-in pair.")]
    [RequiresPermission(FinancesPermissions.Transactions.Create)]
    public async Task<IReadOnlyList<TransactionDto>> TransferAsync(
        Guid fromAccountId, Guid toAccountId, decimal amountOut, DateOnly occurredOn, string description,
        [Description("The amount that arrives, when the currencies differ; null is amountOut.")] decimal? amountIn = null,
        decimal? fxRate = null, string? notes = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateTransferCommand(new CreateTransferInput(
            UserId, fromAccountId, toAccountId, amountOut, amountIn, fxRate, occurredOn, description, notes)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a transaction's description, payee, notes, categories and card number; send every field. Amount and date cannot change: void and record again.")]
    [RequiresPermission(FinancesPermissions.Transactions.Update)]
    public async Task<TransactionDto> UpdateAsync(
        Guid id, string description, string? payee = null, string? notes = null,
        Guid? systemCategoryId = null, Guid? userCategoryId = null, Guid? cardNumberId = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateTransactionCommand(new UpdateTransactionInput(
            UserId, id, description, payee, notes, systemCategoryId, userCategoryId, cardNumberId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_post_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Posts a pending transaction, so it counts in the balance.")]
    [RequiresPermission(FinancesPermissions.Transactions.Post)]
    public async Task<TransactionDto> PostAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new PostTransactionCommand(new PostTransactionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_void_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Voids a transaction: it stops counting, the row stays. For an installment, voidEntirePlan voids every installment.")]
    [RequiresPermission(FinancesPermissions.Transactions.Void)]
    public async Task<TransactionDto> VoidAsync(Guid id, string? reason = null, bool voidEntirePlan = false, CancellationToken ct = default) =>
        (await sender.Send(new VoidTransactionCommand(new VoidTransactionInput(UserId, id, reason, voidEntirePlan)), ct)).Unwrap();

    [McpServerTool(Name = "finances_unvoid_transaction", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Undoes a void.")]
    [RequiresPermission(FinancesPermissions.Transactions.Void)]
    public async Task<TransactionDto> UnvoidAsync(Guid id, bool unvoidEntirePlan = false, CancellationToken ct = default) =>
        (await sender.Send(new UnvoidTransactionCommand(new UnvoidTransactionInput(UserId, id, unvoidEntirePlan)), ct)).Unwrap();

    [McpServerTool(Name = "finances_move_transaction_to_statement", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Moves a card purchase or refund to another statement of the same card, even a closed one, keeping its amount, date and links. Both statements' totals follow.")]
    [RequiresPermission(FinancesPermissions.Transactions.Update)]
    public async Task<TransactionDto> MoveToStatementAsync(Guid id, Guid statementId, CancellationToken ct = default) =>
        (await sender.Send(new MoveTransactionToStatementCommand(new MoveTransactionToStatementInput(UserId, id, statementId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_reverse_transaction", OpenWorld = false, UseStructuredContent = true)]
    [Description("Records the opposite of a posted transaction (a reversal), keeping both in the ledger.")]
    [RequiresPermission(FinancesPermissions.Transactions.Reverse)]
    public async Task<TransactionDto> ReverseAsync(Guid id, string? description = null, CancellationToken ct = default) =>
        (await sender.Send(new ReverseTransactionCommand(new ReverseTransactionInput(UserId, id, description)), ct)).Unwrap();
}
