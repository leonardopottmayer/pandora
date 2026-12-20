using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Application.Dtos;
using Pottmayer.Pandora.Modules.Radar.Application.Services;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Errors;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Commands.UpdateTopic;

public sealed class UpdateTopicCommandHandler(IUnitOfWorkFactory factory, RadarPlugins plugins, TimeProvider timeProvider)
    : CommandHandlerBase<UpdateTopicCommand, TopicDto>
{
    protected override async Task<Result<TopicDto>> HandleAsync(UpdateTopicCommand request, CancellationToken ct)
    {
        var (userId, topicId, s) = (request.Input.UserId, request.Input.TopicId, request.Input.Settings);
        if (!plugins.CanSearchAll(s.Plugins)) return Fail([RadarErrors.InvalidTopic]);
        var result = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var topics = ctx.AcquireRepository<ITopicRepository>();
            var topic = await topics.FindForUserAsync(topicId, userId, token);
            if (topic is null) return Result<Topic>.Failure([RadarErrors.TopicNotFound]);
            if (s.RadarId != topic.RadarId && await ctx.AcquireRepository<IRadarRepository>().FindForUserAsync(s.RadarId, userId, token) is null)
                return Result<Topic>.Failure([RadarErrors.NotFound]);
            var updated = topic.Update(
                s.RadarId, s.Query, s.Language, s.Plugins, s.Filters ?? SourceFilters.None, s.Delivery, s.IntervalMinutes, s.Paused, timeProvider);
            if (updated.IsSuccess) await topics.UpdateAsync(topic, token);
            return updated;
        }, cancellationToken: ct);
        return result.IsFailure ? Fail([.. result.Errors]) : Ok(TopicDto.From(result.Value!));
    }
}
