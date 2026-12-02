namespace Pottmayer.Pandora.Modules.Finances.Application.Dtos;

/// <summary>
/// The accounts' balance in a month: realized up to today and projected from today to the month's end. <c>Today</c>
/// is the realized balance at the last realized day and <c>End</c> the balance the month is expected to close at.
/// A past month has no projection; a future one has no days.
/// </summary>
public sealed record MonthForecastDto(decimal Today, decimal End, IReadOnlyList<ForecastDayDto> Days, IReadOnlyList<ForecastItemDto> Items);

/// <summary>A day's balance: <c>Realized</c> up to today, <c>Projected</c> from today on (today has both).</summary>
public sealed record ForecastDayDto(DateOnly Day, decimal? Realized, decimal? Projected);

/// <summary>
/// Something still expected in the month: a <c>scheduled</c> entry, a <c>recurring</c> occurrence or a <c>statement</c>
/// to pay. <c>Amount</c> is signed (money in is positive) and null when the recurrence has no amount; <c>Id</c> is the
/// entry, the recurrence or the statement.
/// </summary>
public sealed record ForecastItemDto(DateOnly Date, string Source, Guid Id, string Name, decimal? Amount, bool IsEstimate);
