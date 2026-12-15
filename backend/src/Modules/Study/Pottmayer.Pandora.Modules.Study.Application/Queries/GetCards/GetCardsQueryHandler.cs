using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Queries.GetCards;

public sealed class GetCardsQueryHandler(IUnitOfWorkFactory factory, StudyCatalog catalog) : QueryHandlerBase<GetCardsQuery, IReadOnlyList<CardDto>>
{
    protected override async Task<Result<IReadOnlyList<CardDto>>> HandleAsync(GetCardsQuery request, CancellationToken ct)
    {
        var input = request.Input;
        var dtos = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topic = await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return null;
            var cards = await ctx.AcquireRepository<ICardRepository>().ListForTopicAsync(topic.Id, token);
            var schedules = (await ctx.AcquireRepository<ICardScheduleRepository>().ListForCardsAsync([.. cards.Select(c => c.Id)], token))
                .Where(s => s.SchedulerKey == topic.SchedulerKey).ToDictionary(s => s.CardId);
            IReadOnlyList<CardDto> list = [.. cards.Select(c => CardDto.From(c, catalog.GraderFor(c).Key, schedules.GetValueOrDefault(c.Id)))];
            return list;
        }, cancellationToken: ct);

        return dtos is null ? Fail([StudyErrors.TopicNotFound]) : Ok(dtos);
    }
}
