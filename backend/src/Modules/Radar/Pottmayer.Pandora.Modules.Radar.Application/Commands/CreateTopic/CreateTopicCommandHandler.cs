using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.CreateTopic;

public sealed class CreateTopicCommandHandler(IUnitOfWorkFactory factory, RadarPlugins plugins, TimeProvider timeProvider)
    : CommandHandlerBase<CreateTopicCommand, TopicDto>
{
    protected override async Task<Result<TopicDto>> HandleAsync(CreateTopicCommand request, CancellationToken ct)
    {
        var s = request.Input.Settings;
        if (!plugins.CanSearchAll(s.Plugins)) return Fail([RadarErrors.InvalidTopic]);
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<IRadarRepository>().FindForUserAsync(s.RadarId, request.Input.UserId, token) is null)
                return Result<Topic>.Failure([RadarErrors.NotFound]);
            var created = Topic.Create(request.Input.UserId, s.RadarId, s.Query, s.Language, s.Plugins, s.Filters, s.Delivery, s.IntervalMinutes, timeProvider);
            if (created.IsSuccess) await ctx.AcquireRepository<ITopicRepository>().AddAsync(created.Value!, token);
            return created;
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(TopicDto.From(result.Value!));
    }
}
