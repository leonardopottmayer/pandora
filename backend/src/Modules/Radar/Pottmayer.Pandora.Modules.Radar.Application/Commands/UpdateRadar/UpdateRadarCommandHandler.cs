using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateRadar;

public sealed class UpdateRadarCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<UpdateRadarCommand, RadarDto>
{
    protected override async Task<Result<RadarDto>> HandleAsync(UpdateRadarCommand request, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radars = ctx.AcquireRepository<IRadarRepository>();
            var radar = await radars.FindForUserAsync(request.Input.RadarId, request.Input.UserId, token);
            if (radar is null) return Result<UserRadar>.Failure([RadarErrors.NotFound]);
            var updated = radar.Update(request.Input.Settings.ToSettings(), timeProvider);
            if (updated.IsSuccess) await radars.UpdateAsync(radar, token);
            return updated;
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(RadarDto.From(result.Value!));
    }
}
