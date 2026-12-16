namespace Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;

/// <summary>An index's rate for one business day, in percent per day (the Central Bank's CDI 0.050788 = 0.050788% a.d.).</summary>
public sealed record IndexRate(DateOnly On, decimal PercentPerDay);
