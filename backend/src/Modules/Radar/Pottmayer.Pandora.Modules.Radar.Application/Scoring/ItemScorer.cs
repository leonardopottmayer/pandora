using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Identity.Abstractions.Ports;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Radar.Application.Scoring;

/// <summary>
/// The two AI steps (§4.2, §4.3). Each AI call runs outside any transaction; reads before and writes after are
/// short units of work. Items wait when the user's daily limit (§4.5) is spent, and leave the queues after
/// <see cref="QueueWindow"/> or two failed attempts.
/// </summary>
public sealed class ItemScorer(
    IUnitOfWorkFactory factory, ITextCompletion ai, IContentReader reader, IUserPreferencesReader preferences,
    IOptions<RadarOptions> options, TimeProvider timeProvider, ILogger<ItemScorer> logger)
{
    /// <summary>Items older than this are not scored any more: news a week old is not worth the quota.</summary>
    public static readonly TimeSpan QueueWindow = TimeSpan.FromDays(3);

    /// <summary>Feedback examples sent with each relevance call, per side.</summary>
    public const int Examples = 20;

    private const int RadarsPerTick = 5;

    /// <summary>§4.4: an item may join a story seen in the last 48 hours; the call lists at most this many.</summary>
    private static readonly TimeSpan StoryWindow = TimeSpan.FromHours(48);
    private const int StoriesShown = 30;

    private RadarAiOptions Limits => options.Value.Ai;

    public async Task<int> ScoreRelevanceAsync(int batchSize, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        var queue = await factory.ExecuteAsync(RadarModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IRadarItemRepository>().ListRelevanceQueueAsync(now - QueueWindow, RadarsPerTick * batchSize * 4, token), cancellationToken: ct);

        var calls = 0;
        foreach (var group in queue.GroupBy(q => q.RadarItem.RadarId).Take(RadarsPerTick))
        {
            var userId = group.First().RadarItem.UserId;
            var left = Limits.MaxRelevanceItemsPerDay - await CountTodayAsync(userId, quality: false, ct);
            if (left <= 0) continue;
            var batch = group.Take(Math.Min(batchSize, left)).ToList();

            var context = await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            {
                var radar = await ctx.AcquireRepository<IRadarRepository>().GetByIdAsync(group.Key, token);
                var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
                return (Radar: radar,
                    Liked: await radarItems.FeedbackTitlesAsync(group.Key, "up", Examples, token),
                    Disliked: await radarItems.FeedbackTitlesAsync(group.Key, "down", Examples, token));
            }, cancellationToken: ct);
            if (context.Radar is null) continue;

            var language = (await preferences.GetAsync(userId, ct))?.Language ?? "en";
            var text = ScoringPrompts.RelevanceText(context.Radar, context.Liked, context.Disliked, [.. batch.Select(b => (b.Item, b.SourceName))]);
            var answer = await ai.CompleteAsync(userId, ScoringPrompts.RelevanceInstruction(language), text, ct);
            calls++;
            var scores = answer.IsSuccess ? ScoringPrompts.ParseRelevance(answer.Value!, batch.Count) : null;
            if (scores is null) logger.LogInformation("Radar relevance for radar {RadarId} failed: {Errors}.", group.Key, answer.IsSuccess ? "unreadable answer" : string.Join(", ", answer.Errors.Select(e => e.Code)));
            var byNumber = (scores ?? []).ToDictionary(s => s.N);

            await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            {
                var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
                var at = timeProvider.GetUtcNow();
                for (var i = 0; i < batch.Count; i++)
                {
                    if (await radarItems.GetByIdAsync(batch[i].RadarItem.Id, token) is not { } tracked) continue;
                    if (byNumber.TryGetValue(i + 1, out var s)) tracked.ApplyRelevance(s.Relevance, s.Summary, s.Reason, s.Tags, at);
                    else tracked.FailAttempt(at);
                    await radarItems.UpdateAsync(tracked, token);
                }
            }, cancellationToken: ct);
        }
        return calls;
    }

    public async Task<int> ScoreQualityAsync(int take, CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow();
        var queue = await factory.ExecuteAsync(RadarModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IRadarItemRepository>().ListQualityQueueAsync(now - QueueWindow, take, token), cancellationToken: ct);

        var calls = 0;
        var spent = new Dictionary<Guid, int>();
        foreach (var row in queue)
        {
            var (radarItem, item) = (row.RadarItem, row.Item);
            if (!spent.TryGetValue(radarItem.UserId, out var used)) used = spent[radarItem.UserId] = await CountTodayAsync(radarItem.UserId, quality: true, ct);
            if (used >= Limits.MaxQualityItemsPerDay) continue;
            spent[radarItem.UserId] = used + 1;

            // The feed's body when it has one, else the page; a video stands on its description.
            var content = item.Content;
            string? fetched = null;
            if ((content is null || content.Length < 500) && item.Plugin != "youtube")
                content = fetched = await reader.ReadAsync(item.Url, ct) ?? content;
            content ??= item.Excerpt ?? string.Empty;
            if (content.Length > Limits.MaxContentChars) content = content[..Limits.MaxContentChars];

            var language = (await preferences.GetAsync(radarItem.UserId, ct))?.Language ?? "en";
            // §4.4: in a news radar the call also places the item in one of the radar's recent stories, or starts one.
            var stories = await StoriesAsync(radarItem.RadarId, ct);
            var instruction = stories is null ? ScoringPrompts.QualityInstruction : ScoringPrompts.QualityInstruction + ScoringPrompts.StoryInstruction;
            var answer = await ai.CompleteAsync(
                radarItem.UserId, instruction, ScoringPrompts.QualityText(item, row.SourceName, content, language, stories?.Select(s => s.Title).ToList()), ct);
            calls++;
            var score = answer.IsSuccess ? ScoringPrompts.ParseQuality(answer.Value!) : null;

            await factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
            {
                var at = timeProvider.GetUtcNow();
                var radarItems = ctx.AcquireRepository<IRadarItemRepository>();
                if (await radarItems.GetByIdAsync(radarItem.Id, token) is { } tracked)
                {
                    if (score is not null) tracked.ApplyQuality(score.Quality, score.Reason, at);
                    else tracked.FailAttempt(at);
                    if (stories is not null && score is not null) await PlaceInStoryAsync(ctx.AcquireRepository<IStoryRepository>(), tracked, stories, score, at, token);
                    await radarItems.UpdateAsync(tracked, token);
                }
                if (fetched is not null && await ctx.AcquireRepository<IItemRepository>().GetByIdAsync(item.Id, token) is { } stored)
                {
                    stored.SetContent(fetched, at);
                    await ctx.AcquireRepository<IItemRepository>().UpdateAsync(stored, token);
                }
            }, cancellationToken: ct);
        }
        return calls;
    }

    /// <summary>The radar's stories of the last <see cref="StoryWindow"/>, or null when the radar does not group stories.</summary>
    private Task<IReadOnlyList<Story>?> StoriesAsync(Guid radarId, CancellationToken ct) =>
        factory.ExecuteAsync(RadarModule.DatabaseKey, async (ctx, token) =>
        {
            var radar = await ctx.AcquireRepository<IRadarRepository>().GetByIdAsync(radarId, token);
            if (radar is not { GroupStories: true }) return null;
            return (IReadOnlyList<Story>?)await ctx.AcquireRepository<IStoryRepository>()
                .ListRecentAsync(radarId, timeProvider.GetUtcNow() - StoryWindow, StoriesShown, token);
        }, cancellationToken: ct);

    private static async Task PlaceInStoryAsync(
        IStoryRepository repository, RadarItem item, IReadOnlyList<Story> stories, QualityScore score, DateTimeOffset now, CancellationToken ct)
    {
        if (score.Story is { } n && n >= 1 && n <= stories.Count && await repository.GetByIdAsync(stories[n - 1].Id, ct) is { } story)
        {
            story.Join(now);
            await repository.UpdateAsync(story, ct);
            item.JoinStory(story.Id, now);
        }
        else if (score.NewStory is { } title)
        {
            var started = Story.Start(item.UserId, item.RadarId, title, now);
            await repository.AddAsync(started, ct);
            item.JoinStory(started.Id, now);
        }
    }

    // ponytail: the day is UTC, not the user's; a user near midnight may get a few more or fewer calls.
    private Task<int> CountTodayAsync(Guid userId, bool quality, CancellationToken ct)
    {
        var dayStart = new DateTimeOffset(timeProvider.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);
        return factory.ExecuteAsync(RadarModule.DatabaseKey, (ctx, token) =>
            ctx.AcquireRepository<IRadarItemRepository>().CountScoredSinceAsync(userId, dayStart, quality, token), cancellationToken: ct);
    }
}
