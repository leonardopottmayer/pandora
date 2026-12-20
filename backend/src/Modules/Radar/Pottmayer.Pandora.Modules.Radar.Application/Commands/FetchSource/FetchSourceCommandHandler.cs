using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Radar.Application.Fetching;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.FetchSource;

public sealed class FetchSourceCommandHandler(IUnitOfWorkFactory factory, SourceFetcher fetcher) : CommandHandlerBase<FetchSourceCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(FetchSourceCommand request, CancellationToken ct)
    {
        var source = await factory.ExecuteAsync(RadarModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<ISourceRepository>().FindForUserAsync(request.Input.SourceId, request.Input.UserId, token), cancellationToken: ct);
        return source is null ? Fail([RadarErrors.SourceNotFound]) : Ok(await fetcher.FetchAsync(source, ct));
    }
}
