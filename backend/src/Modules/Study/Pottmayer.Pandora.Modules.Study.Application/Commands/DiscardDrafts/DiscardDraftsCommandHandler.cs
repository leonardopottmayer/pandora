using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.DiscardDrafts;

public sealed class DiscardDraftsCommandHandler(IUnitOfWorkFactory factory) : CommandHandlerBase<DiscardDraftsCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(DiscardDraftsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        return await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            if (await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token) is null)
                return Result<int>.Failure([StudyErrors.TopicNotFound]);

            var cards = ctx.AcquireRepository<ICardRepository>();
            var byId = (await cards.ListForTopicAsync(input.TopicId, token)).ToDictionary(c => c.Id);
            var ids = input.CardIds.Distinct().ToList();
            foreach (var id in ids)
            {
                if (!byId.TryGetValue(id, out var card)) return Result<int>.Failure([StudyErrors.CardNotFound]);
                if (card.Status != Card.Draft) return Result<int>.Failure([StudyErrors.NotADraft]);
            }
            foreach (var id in ids) await cards.RemoveAsync(byId[id], token);
            return Result<int>.Success(ids.Count);
        }, cancellationToken: ct);
    }
}
