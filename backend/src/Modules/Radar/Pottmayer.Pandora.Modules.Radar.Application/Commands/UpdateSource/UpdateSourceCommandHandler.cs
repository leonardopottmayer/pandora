using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateSource;

public sealed class UpdateSourceCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider) : CommandHandlerBase<UpdateSourceCommand, SourceDto>
{
    protected override async Task<Result<SourceDto>> HandleAsync(UpdateSourceCommand request, CancellationToken ct)
    {
        var i = request.Input;
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var sources = ctx.AcquireRepository<ISourceRepository>();
            var source = await sources.FindForUserAsync(i.SourceId, i.UserId, token);
            if (source is null) return Result<Source>.Failure([RadarErrors.SourceNotFound]);
            if (i.RadarId != source.RadarId && await ctx.AcquireRepository<IRadarRepository>().FindForUserAsync(i.RadarId, i.UserId, token) is null)
                return Result<Source>.Failure([RadarErrors.NotFound]);
            var updated = source.Update(i.RadarId, i.Name, i.Filters, i.Delivery, i.IntervalMinutes, i.Paused, timeProvider);
            if (updated.IsSuccess) await sources.UpdateAsync(source, token);
            return updated;
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(SourceDto.From(result.Value!));
    }
}
