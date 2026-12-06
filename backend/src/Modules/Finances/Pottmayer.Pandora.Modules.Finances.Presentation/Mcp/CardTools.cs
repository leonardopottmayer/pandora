using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCard;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateCardNumber;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCard;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteCardNumber;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetCardArchived;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCard;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateCardNumber;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCard;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCardAvailableLimit;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCardInstallmentPlans;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetCards;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInstallmentPlan;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's credit cards, their numbers and installment plans, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class CardTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_list_cards", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's credit cards with their ids. Archived ones only when includeArchived is true.")]
    [RequiresPermission(FinancesPermissions.Cards.Read)]
    public async Task<IReadOnlyList<CardDto>> ListAsync(bool includeArchived = false, [Description("Only items carrying all these tag ids.")] IReadOnlyList<Guid>? tags = null, CancellationToken ct = default) =>
        (await sender.Send(new GetCardsQuery(new GetCardsInput(UserId, includeArchived, tags?.ToArray())), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_card", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One card's details, including its numbers.")]
    [RequiresPermission(FinancesPermissions.Cards.Read)]
    public async Task<CardDto> GetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetCardQuery(new GetCardInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_card_available_limit", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A card's limit, what is used and what is available.")]
    [RequiresPermission(FinancesPermissions.Cards.Read)]
    public async Task<CardAvailableLimitDto> AvailableLimitAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetCardAvailableLimitQuery(new GetCardAvailableLimitInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_installment_plans", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("A card's installment plans (purchases split in installments).")]
    [RequiresPermission(FinancesPermissions.Cards.Read)]
    public async Task<IReadOnlyList<InstallmentPlanDto>> ListInstallmentPlansAsync(Guid cardId, CancellationToken ct = default) =>
        (await sender.Send(new GetCardInstallmentPlansQuery(new GetCardInstallmentPlansInput(UserId, cardId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_installment_plan", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One installment plan with its installments.")]
    [RequiresPermission(FinancesPermissions.Cards.Read)]
    public async Task<InstallmentPlanDto> GetInstallmentPlanAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetInstallmentPlanQuery(new GetInstallmentPlanInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_card", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates a credit card, paid from an account.")]
    [RequiresPermission(FinancesPermissions.Cards.Create)]
    public async Task<CardDto> CreateAsync(
        string name, int closingDay, int dueDay, [Description("ISO 4217 code.")] string currency,
        [Description("The account that pays the statements.")] Guid accountId, string? brand = null, decimal? creditLimit = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateCardCommand(new CreateCardInput(UserId, name, brand, creditLimit, closingDay, dueDay, currency, accountId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_card", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a card's editable fields; send every field, read the current ones with finances_get_card.")]
    [RequiresPermission(FinancesPermissions.Cards.Update)]
    public async Task<CardDto> UpdateAsync(
        Guid id, string name, int closingDay, int dueDay, Guid accountId, string? brand = null, decimal? creditLimit = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateCardCommand(new UpdateCardInput(UserId, id, name, brand, creditLimit, closingDay, dueDay, accountId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_archive_card", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives a card: it leaves the lists but keeps its history.")]
    [RequiresPermission(FinancesPermissions.Cards.Update)]
    public async Task<CardDto> ArchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetCardArchivedCommand(new SetCardArchivedInput(UserId, id, true)), ct)).Unwrap();

    [McpServerTool(Name = "finances_unarchive_card", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived card back.")]
    [RequiresPermission(FinancesPermissions.Cards.Update)]
    public async Task<CardDto> UnarchiveAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetCardArchivedCommand(new SetCardArchivedInput(UserId, id, false)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_card", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes a card. Refused while it has transactions; archive it instead.")]
    [RequiresPermission(FinancesPermissions.Cards.Delete)]
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCardCommand(new DeleteCardInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_add_card_number", OpenWorld = false, UseStructuredContent = true)]
    [Description("Adds a physical or virtual number to a card, so purchases can say which number paid.")]
    [RequiresPermission(FinancesPermissions.Cards.Update)]
    public async Task<CardNumberDto> AddNumberAsync(
        Guid cardId, [Description("physical or virtual.")] string kind, [Description("The last four digits.")] string lastFour, string? nickname = null, CancellationToken ct = default) =>
        (await sender.Send(new CreateCardNumberCommand(new CreateCardNumberInput(UserId, cardId, kind, lastFour, nickname)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_card_number", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces a card number's fields.")]
    [RequiresPermission(FinancesPermissions.Cards.Update)]
    public async Task<CardNumberDto> UpdateNumberAsync(
        Guid cardId, Guid numberId, [Description("physical or virtual.")] string kind, string lastFour, string? nickname = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateCardNumberCommand(new UpdateCardNumberInput(UserId, cardId, numberId, kind, lastFour, nickname)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_card_number", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Removes a number from a card.")]
    [RequiresPermission(FinancesPermissions.Cards.Update)]
    public async Task<bool> DeleteNumberAsync(Guid cardId, Guid numberId, CancellationToken ct = default) =>
        (await sender.Send(new DeleteCardNumberCommand(new DeleteCardNumberInput(UserId, cardId, numberId)), ct)).Unwrap();
}
