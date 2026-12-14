using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Application.Services;

/// <summary>The review methods, card kinds and graders registered in DI, found by key (spec §4).</summary>
public sealed class StudyCatalog(IEnumerable<IReviewScheduler> schedulers, IEnumerable<ICardKind> kinds, IEnumerable<IAnswerGrader> graders)
{
    public IReadOnlyList<IReviewScheduler> Schedulers { get; } = [.. schedulers];
    public IReadOnlyList<ICardKind> Kinds { get; } = [.. kinds];
    public IReadOnlyList<IAnswerGrader> Graders { get; } = [.. graders];

    public IReviewScheduler? Scheduler(string key) => Schedulers.FirstOrDefault(s => s.Key == key);
    public ICardKind? Kind(string key) => Kinds.FirstOrDefault(k => k.Key == key);
    public IAnswerGrader? Grader(string key) => Graders.FirstOrDefault(g => g.Key == key);

    /// <summary>The card's grader, else its kind's default, else self when that one is not registered yet.</summary>
    public IAnswerGrader GraderFor(Card card) =>
        Grader(card.GraderKey ?? Kind(card.Kind)?.DefaultGrader ?? SelfGrader.GraderKey) ?? Grader(SelfGrader.GraderKey)!;

    public static JsonObject Parameters(Topic topic) => JsonNode.Parse(topic.SchedulerParams)?.AsObject() ?? [];
}
