using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateRecurringTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteRecurringTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.GenerateRecurringTransactionOccurrence;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.LinkTransactionToRecurrence;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.PauseRecurringTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ResumeRecurringTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateRecurringTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetRecurringTransaction;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetRecurringTransactions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's recurring transactions (bills, salary, subscriptions), as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class RecurrenceTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_recurrences", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's recurring transactions.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Read)]
    public async Task<IReadOnlyList<RecurringTransactionDto>> ListAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetRecurringTransactionsQuery(new GetRecurringTransactionsInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_recurrence", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One recurring transaction.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Read)]
    public async Task<RecurringTransactionDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetRecurringTransactionQuery(new GetRecurringTransactionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_recurrence", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a recurring transaction on an account or a card.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Create)]
    public async Task<RecurringTransactionDto> CreateAsync(
        string name, [Description("income, expense, refund, adjustment, yield, investment-contribution or investment-redemption (transfers have their own tool).")] string kind, string description,
        [Description("daily, weekly, monthly or yearly.")] string frequency, DateOnly startDate,
        Guid? accountId = null, Guid? cardId = null,
        [Description("null when the amount varies.")] decimal? amount = null, bool amountIsEstimate = false,
        string? payee = null, Guid? systemCategoryId = null, Guid? userCategoryId = null,
        [Description("Every N periods.")] short interval = 1, short? dayOfMonth = null,
        [Description("0 = Sunday to 6 = Saturday, for a weekly one.")] short? weekday = null,
        DateOnly? endDate = null, int? maxOccurrences = null,
        [Description("Post each occurrence straight to the ledger instead of the inbox.")] bool autoPost = false,
        [Description("Generate occurrences on schedule.")] bool autoGenerate = true, CancellationToken ct = default) =>
        (await sender.Send(new CreateRecurringTransactionCommand(new CreateRecurringTransactionInput(
            UserId, name, accountId, cardId, kind, amount, amountIsEstimate, description, payee, systemCategoryId, userCategoryId,
            frequency, interval, dayOfMonth, weekday, startDate, endDate, maxOccurrences, autoPost, autoGenerate)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_recurrence", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a recurring transaction's editable fields; send every field, read the current ones with finances_get_recurrence.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Update)]
    public async Task<RecurringTransactionDto> UpdateAsync(
        Guid id, string name, string description, decimal? amount = null, bool amountIsEstimate = false,
        string? payee = null, Guid? systemCategoryId = null, Guid? userCategoryId = null,
        DateOnly? endDate = null, int? maxOccurrences = null, bool autoPost = false, bool autoGenerate = true, CancellationToken ct = default) =>
        (await sender.Send(new UpdateRecurringTransactionCommand(new UpdateRecurringTransactionInput(
            UserId, id, name, amount, amountIsEstimate, description, payee, systemCategoryId, userCategoryId,
            endDate, maxOccurrences, autoPost, autoGenerate)), ct)).Unwrap();

    [McpServerTool(Name = "finances_pause_recurrence", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Pauses a recurring transaction.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Update)]
    public async Task<RecurringTransactionDto> PauseAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new PauseRecurringTransactionCommand(new PauseRecurringTransactionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_resume_recurrence", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Resumes a paused recurring transaction.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Update)]
    public async Task<RecurringTransactionDto> ResumeAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new ResumeRecurringTransactionCommand(new ResumeRecurringTransactionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_generate_recurrence_occurrence", OpenWorld = false, UseStructuredContent = true)]
    [Description("Generates the next occurrence of a recurring transaction now, optionally with other values.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Update)]
    public async Task<GeneratedOccurrenceDto> GenerateAsync(
        Guid id, [Description("inbox (a pending transaction) or transactions (straight to the ledger).")] string destination,
        [Description("Move the schedule to the following occurrence.")] bool advanceSchedule = true,
        DateOnly? occurredOn = null, decimal? amount = null, string? description = null, string? payee = null,
        string? notes = null, Guid? systemCategoryId = null, Guid? userCategoryId = null, CancellationToken ct = default) =>
        (await sender.Send(new GenerateRecurringTransactionOccurrenceCommand(new GenerateRecurringTransactionOccurrenceInput(
            UserId, id, destination, advanceSchedule, occurredOn, amount, description, payee, notes, systemCategoryId, userCategoryId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_link_transaction_to_recurrence", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Marks a transaction already in the ledger (entered by hand or imported) as this period's occurrence of a recurring transaction. That period's open pending suggestion is resolved as it, or else the upcoming scheduled date is skipped, so nothing is counted twice.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Update)]
    public async Task<LinkTransactionToRecurrenceResult> LinkTransactionAsync(
        Guid transactionId, Guid recurringTransactionId, CancellationToken ct = default) =>
        (await sender.Send(new LinkTransactionToRecurrenceCommand(
            new LinkTransactionToRecurrenceInput(UserId, transactionId, recurringTransactionId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_recurrence", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a recurring transaction; occurrences already generated stay.")]
    [RequiresPermission(FinancesPermissions.Recurrences.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteRecurringTransactionCommand(new DeleteRecurringTransactionInput(UserId, id)), ct)).Unwrap();
}
