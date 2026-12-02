using System.Text.RegularExpressions;
using Pottmayer.Pandora.Modules.Finances.Abstractions;
using Pottmayer.Pandora.Modules.Finances.Application.Dtos;
using Pottmayer.Pandora.Modules.Finances.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Pandora.Modules.Finances.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.SaveChartView;

public sealed partial class SaveChartViewCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<SaveChartViewCommand, ChartViewDto>
{
    protected override async Task<Result<ChartViewDto>> HandleAsync(SaveChartViewCommand request, CancellationToken ct)
    {
        var input = request.Input;
        if (!IsKey(input.CardKey, ChartView.MaxCardKeyLength) || (input.View is not null && !IsKey(input.View, ChartView.MaxViewLength)))
            return Fail(AnalyticsErrors.InvalidChartView);

        var view = await factory.ExecuteAsync(FinancesModule.DatabaseKey, async (ctx, token) =>
        {
            var repo = ctx.AcquireRepository<IChartViewRepository>();
            var existing = await repo.FindAsync(input.UserId, input.CardKey, token);
            var view = existing ?? ChartView.Create(input.UserId, input.CardKey, timeProvider);
            view.Change(input.View, input.Collapsed, timeProvider);

            if (existing is null) await repo.AddAsync(view, token);
            else await repo.UpdateAsync(view, token);
            return view;
        }, cancellationToken: ct);

        return Ok(ChartViewDto.From(view));
    }

    private static bool IsKey(string value, int maxLength) => value.Length <= maxLength && KeyPattern().IsMatch(value);

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex KeyPattern();
}
