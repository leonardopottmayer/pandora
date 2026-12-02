using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Finances.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Queries.GetMonthForecast;

public sealed class GetMonthForecastQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetMonthForecastQuery, MonthForecastDto>
{
    protected override async Task<Result<MonthForecastDto>> HandleAsync(GetMonthForecastQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var (from, to) = LedgerAnalytics.Month(input.Month);
        if (LedgerAnalytics.Validate(LedgerAnalytics.CurrencyOnly(input.Currency), from, to) is { } error)
            return Fail(error);

        // PV-5: a future month is not projected.
        if (from > input.Today) return Ok(new MonthForecastDto(0, 0, [], []));
        var current = input.Today <= to;
        var lastRealized = current ? input.Today : to;

        var data = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var code = CurrencyCode.Create(input.Currency);
            var accounts = (await ctx.AcquireRepository<IAccountRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(a => a.Currency == code).Select(a => a.Id).ToHashSet();
            var reader = ctx.AcquireRepository<ILedgerAnalyticsReader>();
            var opening = (await reader.AccountMonthSumsAsync(input.UserId, input.Currency, from.AddDays(-1), token))
                .Where(s => accounts.Contains(s.AccountId))
                .Sum(s => s.Amount * TransactionKind.FromValue(s.Kind).Sign);
            var entries = (await reader.AccountEntriesAsync(input.UserId, input.Currency, from, to, token))
                .Where(t => accounts.Contains(t.AccountId!.Value)).ToList();
            if (!current) return (opening, entries, Recurrings: new List<RecurringTransaction>(), Cards: new Dictionary<Guid, string>(), Statements: new List<CardStatement>());

            // PV-2: only the accounts' recurrences; the card's reach the cash through the statement.
            var recurrings = (await ctx.AcquireRepository<IRecurringTransactionRepository>().GetAllForUserAsync(input.UserId, token))
                .Where(r => r.Status == RecurringTransactionStatus.Active && r.AccountId is { } a && accounts.Contains(a)
                    && (r.Kind == TransactionKind.Income.Value || r.Kind == TransactionKind.Expense.Value))
                .ToList();
            var cards = (await ctx.AcquireRepository<ICardRepository>().GetAllForUserAsync(input.UserId, includeArchived: true, token))
                .Where(c => c.Currency == code).ToDictionary(c => c.Id, c => c.Name);
            var statements = (await ctx.AcquireRepository<ICardStatementRepository>().GetUnpaidAsync(input.UserId, token))
                .Where(s => cards.ContainsKey(s.CardId) && s.RemainingAmount > 0 && s.DueDate <= to)
                .ToList();
            return (opening, entries, Recurrings: recurrings, Cards: cards, Statements: statements);
        }, cancellationToken: ct);

        var posted = data.entries.Where(t => t.Status == TransactionStatus.Posted).ToLookup(t => t.OccurredOn);
        var balance = data.opening;
        var days = new List<ForecastDayDto>();
        for (var day = from; day <= lastRealized; day = day.AddDays(1))
        {
            balance += posted[day].Sum(t => t.Amount * t.Kind.Sign);
            days.Add(new ForecastDayDto(day, balance, null));
        }
        var today = balance;
        if (!current) return Ok(new MonthForecastDto(today, today, days, []));

        // PV-4: what should already have happened is expected today.
        DateOnly When(DateOnly date) => date < input.Today ? input.Today : date;
        var items = new List<ForecastItemDto>();
        // Scheduled: pending entries, and posted ones dated after today (a recurrence generated ahead of its date).
        items.AddRange(data.entries.Where(t => t.Status == TransactionStatus.Pending || t.OccurredOn > input.Today)
            .Select(t => new ForecastItemDto(When(t.OccurredOn), "scheduled", t.Id, t.Description, t.Amount * t.Kind.Sign, false)));

        // PV-1: the occurrences already turned into an entry (posted in the month or scheduled) are not expected again.
        var covered = data.entries.Where(t => t.RecurringTransactionId is not null).CountBy(t => t.RecurringTransactionId!.Value)
            .ToDictionary(c => c.Key, c => c.Value);
        foreach (var r in data.Recurrings)
        {
            var sign = TransactionKind.FromValue(r.Kind).Sign;
            items.AddRange(LedgerAnalytics.OccurrencesIn(r, from, to).Skip(covered.GetValueOrDefault(r.Id))
                .Select(date => new ForecastItemDto(When(date), "recurring", r.Id, r.Name, r.Amount * sign, r.AmountIsEstimate)));
        }

        items.AddRange(data.Statements.Select(s =>
            new ForecastItemDto(When(s.DueDate), "statement", s.Id, data.Cards[s.CardId], -s.RemainingAmount, false)));
        items.Sort((a, b) => a.Date.CompareTo(b.Date));

        // PV-3: an item without an amount is listed but adds nothing.
        var byDay = items.ToLookup(i => i.Date);
        days[^1] = days[^1] with { Projected = today + byDay[input.Today].Sum(i => i.Amount ?? 0) };
        balance = days[^1].Projected!.Value;
        for (var day = input.Today.AddDays(1); day <= to; day = day.AddDays(1))
        {
            balance += byDay[day].Sum(i => i.Amount ?? 0);
            days.Add(new ForecastDayDto(day, null, balance));
        }

        return Ok(new MonthForecastDto(today, balance, days, items));
    }
}
