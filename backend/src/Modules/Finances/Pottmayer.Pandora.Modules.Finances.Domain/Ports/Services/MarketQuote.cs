namespace Pottmayer.Pandora.Modules.Finances.Domain.Ports.Services;

/// <summary>A price or a value fetched from a market source, for one date.</summary>
public sealed record MarketQuote(DateOnly On, decimal Value);
