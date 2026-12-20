using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.DeleteRadar;

public sealed class DeleteRadarCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<DeleteRadarCommand, bool>
{
    protected override async Task<Result<bool>> HandleAsync(DeleteRadarCommand request, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radars = ctx.AcquireRepository<IRadarRepository>();
            var radar = await radars.FindForUserAsync(request.Input.RadarId, request.Input.UserId, token);
            if (radar is null) return Result<bool>.Failure([RadarErrors.NotFound]);
            radar.Archive(timeProvider);
            await radars.UpdateAsync(radar, token);

            // An archived radar fetches nothing: its sources are paused with it.
            var sources = ctx.AcquireRepository<ISourceRepository>();
            foreach (var source in await sources.ListForUserAsync(request.Input.UserId, radar.Id, token))
            {
                source.Update(source.RadarId, source.Name, source.Filters, source.Delivery, source.IntervalMinutes, paused: true, timeProvider);
                await sources.UpdateAsync(source, token);
            }
            return Result<bool>.Success(true);
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(true);
    }
}
