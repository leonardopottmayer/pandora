using Pottmayer.Pandora.Modules.Finances.Application.Services;
using Pottmayer.Pandora.Modules.Finances.Domain.Errors;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;

namespace Pottmayer.Pandora.Modules.Finances.Application.Commands.RefreshQuotes;

public sealed class RefreshQuotesCommandHandler(MarketQuotes quotes, QuoteRefreshThrottle throttle)
    : CommandHandlerBase<RefreshQuotesCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(RefreshQuotesCommand request, CancellationToken ct)
    {
        if (!throttle.TryEnter(request.Input.UserId)) return Fail(AssetErrors.QuotesTooSoon);
        return Ok(await quotes.RefreshAsync(request.Input.UserId, ct));
    }
}
