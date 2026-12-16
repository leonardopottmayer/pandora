using System.ComponentModel;
using ModelContextProtocol.Server;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.AddPositionMovement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CloseStatement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateAssetClass;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.CreatePosition;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.DeleteAssetClass;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.ReportPositionValues;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RefreshQuotes;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.RunImportParsing;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetAssetArchived;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.SetAssetClassArchived;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UndoPositionMovement;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAsset;
using Pottmayer.Pandora.Modules.Finances.Application.Commands.UpdateAssetClass;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAssetClasses;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetAssets;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetInvestmentsSummary;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetPosition;
using Pottmayer.Pandora.Modules.Finances.Application.Queries.GetPositions;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Tars.Ai.Mcp.Extensions;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Pottmayer.Tars.UserContext.Abstractions.Context;

namespace Pottmayer.Pandora.Modules.Finances.Presentation.Mcp;

/// <summary>The user's investments: asset classes, assets and positions, as MCP tools (docs/architecture/en/mcp-server.md).</summary>
[McpServerToolType]
public sealed class InvestmentTools(ISender sender, IUserContextAccessor<UserData> userContextAccessor)
{
    private Guid UserId => userContextAccessor.Context.User!.Id;

    [McpServerTool(Name = "finances_get_investments_summary", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("The whole portfolio: invested, current value and return, per class.")]
    [RequiresPermission(FinancesPermissions.Investments.Read)]
    public async Task<InvestmentsSummaryDto> SummaryAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetInvestmentsSummaryQuery(new GetInvestmentsSummaryInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_asset_classes", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's asset classes (stocks, fixed income and so on).")]
    [RequiresPermission(FinancesPermissions.Investments.Read)]
    public async Task<IReadOnlyList<AssetClassDto>> ListClassesAsync(CancellationToken ct = default) =>
        (await sender.Send(new GetAssetClassesQuery(new GetAssetClassesInput(UserId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_asset_class", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates an asset class.")]
    [RequiresPermission(FinancesPermissions.Investments.Create)]
    public async Task<AssetClassDto> CreateClassAsync(string name, [Description("unit (quantity times price, like stocks) or application (an amount that grows, like a CDB).")] string behavior, CancellationToken ct = default) =>
        (await sender.Send(new CreateAssetClassCommand(new CreateAssetClassInput(UserId, name, behavior)), ct)).Unwrap();

    [McpServerTool(Name = "finances_rename_asset_class", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Renames an asset class.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<AssetClassDto> RenameClassAsync(Guid id, string name, CancellationToken ct = default) =>
        (await sender.Send(new UpdateAssetClassCommand(new UpdateAssetClassInput(UserId, id, name)), ct)).Unwrap();

    [McpServerTool(Name = "finances_archive_asset_class", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives an asset class.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<AssetClassDto> ArchiveClassAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetAssetClassArchivedCommand(new SetAssetClassArchivedInput(UserId, id, true)), ct)).Unwrap();

    [McpServerTool(Name = "finances_unarchive_asset_class", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived asset class back.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<AssetClassDto> UnarchiveClassAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetAssetClassArchivedCommand(new SetAssetClassArchivedInput(UserId, id, false)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_asset_class", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an asset class with no assets.")]
    [RequiresPermission(FinancesPermissions.Investments.Delete)]
    public async Task<bool> DeleteClassAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAssetClassCommand(new DeleteAssetClassInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_assets", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's assets (a stock, a fund, a CDB), optionally of one class or matching a search.")]
    [RequiresPermission(FinancesPermissions.Investments.Read)]
    public async Task<IReadOnlyList<AssetDto>> ListAssetsAsync(Guid? classId = null, string? search = null, CancellationToken ct = default) =>
        (await sender.Send(new GetAssetsQuery(new GetAssetsInput(UserId, classId, search)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_asset", OpenWorld = false, UseStructuredContent = true)]
    [Description("Creates an asset in a class. Without quoteSource it is quoted by its class default (B3 tickers via brapi, coins via CoinGecko, a currency held in BRL via the PTAX).")]
    [RequiresPermission(FinancesPermissions.Investments.Create)]
    public async Task<AssetDto> CreateAssetAsync(
        Guid assetClassId, string name, [Description("ISO 4217 code.")] string currency, [Description("The ticker (PETR4).")] string? code = null,
        string? isin = null, string? issuer = null,
        [Description("brapi, coingecko, ptax, or none to report values by hand.")] string? quoteSource = null,
        [Description("The symbol at the source: a B3 ticker, a CoinGecko id (bitcoin), a currency code (USD).")] string? quoteSymbol = null,
        CancellationToken ct = default) =>
        (await sender.Send(new CreateAssetCommand(new CreateAssetInput(
            UserId, assetClassId, name, code, isin, issuer, currency, quoteSource, quoteSymbol)), ct)).Unwrap();

    [McpServerTool(Name = "finances_update_asset", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Replaces an asset's name, code, ISIN and issuer; assetClassId moves it to another class; quoteSource changes its quote (none turns it off; omitted keeps it).")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<AssetDto> UpdateAssetAsync(
        Guid id, string name, string? code = null, string? isin = null, string? issuer = null, Guid? assetClassId = null,
        [Description("brapi, coingecko, ptax or none.")] string? quoteSource = null, string? quoteSymbol = null, CancellationToken ct = default) =>
        (await sender.Send(new UpdateAssetCommand(new UpdateAssetInput(UserId, id, name, code, isin, issuer, assetClassId, quoteSource, quoteSymbol)), ct)).Unwrap();

    [McpServerTool(Name = "finances_archive_asset", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Archives an asset.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<AssetDto> ArchiveAssetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetAssetArchivedCommand(new SetAssetArchivedInput(UserId, id, true)), ct)).Unwrap();

    [McpServerTool(Name = "finances_unarchive_asset", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Brings an archived asset back.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<AssetDto> UnarchiveAssetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new SetAssetArchivedCommand(new SetAssetArchivedInput(UserId, id, false)), ct)).Unwrap();

    [McpServerTool(Name = "finances_delete_asset", Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Deletes an asset with no positions.")]
    [RequiresPermission(FinancesPermissions.Investments.Delete)]
    public async Task<bool> DeleteAssetAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new DeleteAssetCommand(new DeleteAssetInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_list_positions", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Lists the user's positions (an asset held in an account). Closed ones only when includeClosed is true.")]
    [RequiresPermission(FinancesPermissions.Investments.Read)]
    public async Task<IReadOnlyList<PositionDto>> ListPositionsAsync(Guid? accountId = null, Guid? classId = null, bool includeClosed = false, CancellationToken ct = default) =>
        (await sender.Send(new GetPositionsQuery(new GetPositionsInput(UserId, accountId, classId, includeClosed)), ct)).Unwrap();

    [McpServerTool(Name = "finances_get_position", ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("One position with its movements and valuations.")]
    [RequiresPermission(FinancesPermissions.Investments.Read)]
    public async Task<PositionDetailDto> GetPositionAsync(Guid id, CancellationToken ct = default) =>
        (await sender.Send(new GetPositionQuery(new GetPositionInput(UserId, id)), ct)).Unwrap();

    [McpServerTool(Name = "finances_create_position", OpenWorld = false, UseStructuredContent = true)]
    [Description("Opens a position: an asset held in an investment account, from a first buy or an opening balance.")]
    [RequiresPermission(FinancesPermissions.Investments.Create)]
    public async Task<PositionDto> CreatePositionAsync(
        Guid accountId, Guid assetId, [Description("opening (already held) or buy.")] string kind, DateOnly occurredOn,
        [Description("For a unit asset.")] decimal? quantity = null, decimal? unitPrice = null, decimal? averageCost = null,
        [Description("For an application asset.")] decimal? investedAmount = null, decimal? currentValue = null, decimal costs = 0m,
        [Description("Fixed income index: cdi, selic, ipca, pre or other.")] string? index = null,
        [Description("Percent of the index (110 for 110% of CDI).")] decimal? indexPercent = null,
        [Description("Fixed rate on top of the index, in percent a year (IPCA + 6).")] decimal? spreadRate = null,
        DateOnly? maturityOn = null, string? notes = null, CancellationToken ct = default) =>
        (await sender.Send(new CreatePositionCommand(new CreatePositionInput(
            UserId, accountId, assetId, kind, occurredOn, quantity, unitPrice, averageCost, investedAmount,
            currentValue, costs, index, indexPercent, spreadRate, maturityOn, notes)), ct)).Unwrap();

    [McpServerTool(Name = "finances_add_position_movement", OpenWorld = false, UseStructuredContent = true)]
    [Description("Records a movement on a position: buy, sell, redemption, maturity, income, split or come-cotas.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<PositionDto> AddMovementAsync(
        Guid positionId, [Description("buy, sell, redemption, maturity, income, split or come-cotas.")] string kind, DateOnly occurredOn,
        decimal? quantity = null, decimal? unitPrice = null, decimal? grossAmount = null, decimal costs = 0m,
        decimal taxWithheld = 0m, [Description("For income: dividend, interest-on-equity, rent, coupon or other.")] string? incomeKind = null,
        [Description("For a split: new quantity per old one.")] decimal? splitFactor = null, string? notes = null, CancellationToken ct = default) =>
        (await sender.Send(new AddPositionMovementCommand(new AddPositionMovementInput(
            UserId, positionId, kind, occurredOn, quantity, unitPrice, grossAmount, costs, taxWithheld, incomeKind, splitFactor, notes)), ct)).Unwrap();

    [McpServerTool(Name = "finances_undo_position_movement", Destructive = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Undoes the latest movement of a position. Each call undoes one more.")]
    [RequiresPermission(FinancesPermissions.Investments.Delete)]
    public async Task<bool> UndoMovementAsync(Guid positionId, CancellationToken ct = default) =>
        (await sender.Send(new UndoPositionMovementCommand(new UndoPositionMovementInput(UserId, positionId)), ct)).Unwrap();

    [McpServerTool(Name = "finances_report_position_values", Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Records what positions are worth on a date (the current value of an application, read from the broker).")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<IReadOnlyList<PositionValuationDto>> ReportValuesAsync(DateOnly valuedOn, IReadOnlyList<PositionValueItem> items, CancellationToken ct = default) =>
        (await sender.Send(new ReportPositionValuesCommand(new ReportPositionValuesInput(UserId, valuedOn, items)), ct)).Unwrap();

    [McpServerTool(Name = "finances_refresh_quotes", Idempotent = true, OpenWorld = true, UseStructuredContent = true)]
    [Description("Fetches the user's market prices and CDI/Selic rates now and updates quoted and curve-valued positions; returns how many values were written. Once per 15 minutes.")]
    [RequiresPermission(FinancesPermissions.Investments.Update)]
    public async Task<int> RefreshQuotesAsync(CancellationToken ct = default) =>
        (await sender.Send(new RefreshQuotesCommand(new RefreshQuotesInput(UserId)), ct)).Unwrap();
}
