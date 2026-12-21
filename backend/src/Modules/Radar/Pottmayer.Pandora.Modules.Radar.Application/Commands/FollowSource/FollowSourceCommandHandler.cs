using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Pandora.Modules.Radar.Application.Fetching;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.FollowSource;

public sealed class FollowSourceCommandHandler(IUnitOfWorkFactory factory, SourceResolver resolver, SourceFetcher fetcher, TimeProvider timeProvider)
    : CommandHandlerBase<FollowSourceCommand, SourceDto>
{
    protected override async Task<Result<SourceDto>> HandleAsync(FollowSourceCommand request, CancellationToken ct)
    {
        var i = request.Input;
        // Resolved again here, so what is stored is what the plugin normalized, not what the client sent.
        var resolved = await resolver.ResolveAsync(i.Plugin, i.Values, ct);
        if (resolved.IsFailure) return Fail([.. resolved.Errors]);
        var r = resolved.Value!;

        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<IRadarRepository>().FindForUserAsync(i.RadarId, i.UserId, token) is null)
                return Result<Source>.Failure([RadarErrors.NotFound]);
            var sources = ctx.AcquireRepository<ISourceRepository>();
            if (await sources.ExistsAsync(i.RadarId, r.Plugin, r.Config, token)) return Result<Source>.Failure([RadarErrors.AlreadyFollowed]);

            var created = Source.Create(i.UserId, i.RadarId, r.Plugin, r.Name, r.IconUrl, r.Config, i.Filters, i.Delivery, i.IntervalMinutes, timeProvider);
            if (created.IsSuccess) await sources.AddAsync(created.Value!, token);
            return created;
        }, cancellationToken: ct);
        if (result.IsFailure) return Fail([.. result.Errors]);

        await fetcher.FetchAsync(result.Value!, ct);
        return Ok(await ReloadAsync(result.Value!.Id, ct));
    }

    private Task<SourceDto> ReloadAsync(Guid id, CancellationToken ct) =>
        factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            SourceDto.From((await ctx.AcquireRepository<ISourceRepository>().GetByIdAsync(id, token))!), cancellationToken: ct);
}
