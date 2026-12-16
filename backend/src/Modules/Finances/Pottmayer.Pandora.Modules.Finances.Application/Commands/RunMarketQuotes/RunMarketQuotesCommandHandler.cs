using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.RunMarketQuotes;

public sealed class RunMarketQuotesCommandHandler(MarketQuotes quotes) : CommandHandlerBase<RunMarketQuotesCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(RunMarketQuotesCommand request, CancellationToken ct)
        => Ok(await quotes.RefreshAsync(null, ct));
}
