using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Notes.Abstractions.Study;
using Pottmayer.Pandora.Modules.Study.Abstractions;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Errors;
using Pottmayer.Pandora.Modules.Study.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Study.Application.Commands.GenerateCards;

public sealed class GenerateCardsCommandHandler(
    IUnitOfWorkFactory factory, StudyCatalog catalog, INoteStudySource notes, ITextCompletion completion, TimeProvider timeProvider)
    : CommandHandlerBase<GenerateCardsCommand, GenerateCardsDto>
{
    protected override async Task<Result<GenerateCardsDto>> HandleAsync(GenerateCardsCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var kinds = input.Kinds.Distinct().ToList();
        if (kinds.Count == 0 || input.PerPage is < 1 or > 20) return Fail([StudyErrors.InvalidGeneration]);
        if (kinds.Any(k => catalog.Kind(k) is null)) return Fail([StudyErrors.UnknownCardKind]);

        var found = await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var topic = await ctx.AcquireRepository<ITopicRepository>().FindForUserAsync(input.TopicId, input.UserId, token);
            if (topic is null) return null;
            var sources = await ctx.AcquireRepository<ITopicSourceRepository>().ListForTopicAsync(topic.Id, token);
            var cards = await ctx.AcquireRepository<ICardRepository>().ListForTopicAsync(topic.Id, token);
            return new { sources, cards };
        }, cancellationToken: ct);
        if (found is null) return Fail([StudyErrors.TopicNotFound]);

        var covered = false;
        foreach (var source in found.sources)
        {
            var read = await notes.ReadAsync(input.UserId, SourceReader.Ref(source), ct);
            if (read.IsSuccess && read.Value!.Pages.Any(p => p.PageId == input.PageId)) { covered = true; break; }
        }
        if (!covered) return Fail([StudyErrors.PageNotInTopic]);

        var pageRead = await notes.ReadPageTextAsync(input.UserId, input.PageId, ct);
        if (pageRead.IsFailure) return Fail([StudyErrors.SourceUnavailable]);
        var page = pageRead.Value!;
        if (page.Blocks.Count == 0) return Fail([StudyErrors.EmptyPage]);

        // Existing questions of the topic, drafts included, so neither the AI nor a later page repeats them.
        var questions = found.cards
            .Select(c => (Card: c, Kind: catalog.Kind(c.Kind)))
            .Where(c => c.Kind is not null)
            .Select(c => (Key: CardGeneration.QuestionKey(c.Kind!, c.Card.ContentJson()), Text: CardGeneration.Question(c.Kind!, c.Card.ContentJson())))
            .ToList();
        var seen = questions.Select(q => q.Key).ToHashSet();

        var parts = CardGeneration.Split(page.Blocks);
        var pageLength = page.Blocks.Sum(b => b.Text.Length);
        var drafts = new List<Card>();
        int invalid = 0, repeated = 0;
        foreach (var part in parts)
        {
            var reply = await completion.CompleteAsync(input.UserId, CardGeneration.Instruction,
                CardGeneration.Input(page.Title, part, kinds, CardGeneration.CountFor(part, pageLength, input.PerPage),
                    [.. questions.Select(q => q.Text)]), ct);
            if (reply.IsFailure) return Fail([.. reply.Errors]);

            var proposed = CardGeneration.Parse(reply.Value!);
            if (proposed is null) return Fail([StudyErrors.InvalidGeneratedCards]);

            var partIds = part.Select(b => b.Id).ToHashSet();
            foreach (var card in proposed)
            {
                var kind = kinds.Contains(card.Kind) ? catalog.Kind(card.Kind) : null;
                if (kind is null || kind.Validate(card.Content).IsFailure) { invalid++; continue; }
                var key = CardGeneration.QuestionKey(kind, card.Content);
                if (!seen.Add(key)) { repeated++; continue; }

                var draft = Card.CreateDraft(input.UserId, input.TopicId, kind, card.Content, page.PageId, page.Version,
                    [.. card.Blocks.Where(partIds.Contains).Distinct()], timeProvider);
                if (draft.IsFailure) { invalid++; continue; }
                drafts.Add(draft.Value!);
            }
        }

        await factory.ExecuteAsync(StudyModule.DatabaseKey, async (ctx, token) =>
        {
            var cards = ctx.AcquireRepository<ICardRepository>();
            foreach (var draft in drafts) await cards.AddAsync(draft, token);

            var pages = ctx.AcquireRepository<ISourcePageRepository>();
            var mark = (await pages.ListForTopicAsync(input.TopicId, token)).FirstOrDefault(p => p.PageId == page.PageId);
            if (mark is null)
            {
                mark = SourcePage.Create(input.TopicId, page.PageId, input.UserId, page.Version);
                mark.Generated(page.Version, timeProvider.GetUtcNow());
                await pages.AddAsync(mark, token);
            }
            else
            {
                mark.Generated(page.Version, timeProvider.GetUtcNow());
                await pages.UpdateAsync(mark, token);
            }
        }, cancellationToken: ct);

        return Ok(new GenerateCardsDto(
            [.. drafts.Select(d => CardDto.From(d, catalog.GraderFor(d).Key, null))], invalid, repeated, parts.Count));
    }
}
