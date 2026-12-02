namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>What was spent on a tag in a period (purchases minus refunds).</summary>
public sealed record TagAmountDto(Guid TagId, decimal Amount);
