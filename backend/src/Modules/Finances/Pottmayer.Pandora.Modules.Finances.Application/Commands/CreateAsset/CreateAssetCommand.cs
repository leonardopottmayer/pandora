using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Security.Authorization.Abstractions;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.CreateAsset;

public sealed record CreateAssetInput(
    Guid UserId, Guid AssetClassId, string Name, string? Code, string? Isin, string? Issuer, string Currency,
    string? QuoteSource = null, string? QuoteSymbol = null);

/// <summary>
/// Registers an asset the user owns or will own. Without a quote it takes its class's default (a B3 ticker to
/// brapi, a coin to CoinGecko, a currency to the PTAX); <c>none</c> leaves it reported by hand.
/// </summary>
[RequiresPermission(FinancesPermissions.Investments.Create)]
public sealed class CreateAssetCommand(CreateAssetInput input) : CommandBase<CreateAssetInput, AssetDto>(input);
