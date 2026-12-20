using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Tars.Core.Cqrs.Commands;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateRadar;

public sealed class CreateRadarCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<CreateRadarCommand, RadarDto>
{
    protected override async Task<Result<RadarDto>> HandleAsync(CreateRadarCommand request, CancellationToken ct)
    {
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radars = ctx.AcquireRepository<IRadarRepository>();
            var position = (await radars.ListForUserAsync(request.Input.UserId, token)).Select(r => r.Position + 1).DefaultIfEmpty(0).Max();
            var created = UserRadar.Create(request.Input.UserId, request.Input.Settings.ToSettings(), position, timeProvider);
            if (created.IsSuccess) await radars.AddAsync(created.Value!, token);
            return created;
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(RadarDto.From(result.Value!));
    }
}
