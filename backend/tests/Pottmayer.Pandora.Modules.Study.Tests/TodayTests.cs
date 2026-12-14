using Xunit;
using System.Text.Json.Nodes;
using Pottmayer.Pandora.Modules.Study.Application.Dtos;
using Pottmayer.Pandora.Modules.Study.Application.Queries.GetToday;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Study.Domain.Cards;
using Pottmayer.Pandora.Modules.Study.Domain.Scheduling;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class TodayTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly DateTimeOffset Midnight = new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = Midnight.AddHours(9);
    private static readonly StudyDay Day = new(Now, Midnight, Midnight.AddDays(1), TimeZoneInfo.Utc);

    private static readonly StudyCatalog Catalog = new(
        [new FsrsScheduler()], [new BasicCardKind()], [new SelfGrader(), new ExactGrader()]);

    private readonly List<Topic> topics = [];
    private readonly List<Card> cards = [];
    private readonly List<CardSchedule> schedules = [];
    private readonly List<Review> reviews = [];

    private Topic AddTopic(string name, int newPerDay = 10, int reviewsPerDay = 100)
    {
        var topic = Topic.Create(User, new TopicSettings(name, null, null, null, newPerDay, reviewsPerDay), "fsrs", "{}",
            new FixedTime(Midnight.AddDays(-30))).Value!;
        topics.Add(topic);
        return topic;
    }

    /// <param name="reps">0 makes a new card.</param>
    private Card AddCard(Topic topic, DateTimeOffset due, int reps = 0, DateTimeOffset? last = null, DateTimeOffset? created = null)
    {
        var card = Card.Create(User, topic.Id, new BasicCardKind(), JsonNode.Parse("""{"front":"f","back":"b"}""")!.AsObject(),
            null, null, null, new FixedTime(created ?? Midnight.AddDays(-30))).Value!;
        cards.Add(card);
        schedules.Add(CardSchedule.Create(card.Id, User, "fsrs", new ScheduleProgress(new ScheduleState(due, []), reps, 0, last)));
        return card;
    }

    private void Answered(Card card, DateTimeOffset at) =>
        reviews.Add(Review.Create(User, card.Id, at, Rating.Good, "self", null, null, null, null, "fsrs", at, at));

    private TodayDto Build() => GetTodayQueryHandler.Build(Catalog, Day, topics, cards, schedules, reviews);

    [Fact]
    public void New_cards_stop_at_the_daily_limit_and_the_rest_is_counted()
    {
        var topic = AddTopic("Kafka", newPerDay: 2);
        for (var i = 0; i < 5; i++) AddCard(topic, Midnight.AddDays(-1), created: Midnight.AddDays(-10 + i));

        var today = Build();

        Assert.Equal(2, today.Cards.Count);
        Assert.All(today.Cards, c => Assert.True(c.IsNew));
        Assert.Equal(3, today.MoreNew);
    }

    [Fact]
    public void Cards_first_answered_today_use_up_the_new_card_limit()
    {
        var topic = AddTopic("Kafka", newPerDay: 2);
        var seen = AddCard(topic, Midnight.AddDays(2), reps: 1, last: Now.AddHours(-1));
        Answered(seen, Now.AddHours(-1));
        for (var i = 0; i < 3; i++) AddCard(topic, Midnight, created: Midnight.AddDays(-10 + i));

        Assert.Single(Build().Cards);
    }

    [Fact]
    public void The_most_overdue_card_relative_to_its_interval_comes_first_and_new_cards_last()
    {
        var topic = AddTopic("Kafka");
        var fresh = AddCard(topic, Midnight);
        var slightly = AddCard(topic, Now.AddDays(-1), reps: 3, last: Now.AddDays(-11));   // 1 day late on 10
        var badly = AddCard(topic, Now.AddDays(-10), reps: 2, last: Now.AddDays(-12));     // 10 days late on 2

        Assert.Equal([badly.Id, slightly.Id, fresh.Id], Build().Cards.Select(c => c.CardId));
    }

    [Fact]
    public void Topics_take_turns()
    {
        var a = AddTopic("A");
        var b = AddTopic("B");
        for (var i = 0; i < 3; i++) AddCard(a, Now.AddDays(-1 - i), reps: 1, last: Now.AddDays(-5));
        for (var i = 0; i < 3; i++) AddCard(b, Now.AddDays(-1 - i), reps: 1, last: Now.AddDays(-5));

        var order = Build().Cards.Select(c => c.TopicId).ToList();

        Assert.Equal(6, order.Count);
        for (var i = 1; i < order.Count; i++) Assert.NotEqual(order[i - 1], order[i]);
    }

    [Fact]
    public void A_card_forgotten_today_comes_back_even_past_the_review_limit()
    {
        var topic = AddTopic("Kafka", reviewsPerDay: 0);
        var relearning = AddCard(topic, Now.AddMinutes(5), reps: 3, last: Now.AddMinutes(-5));
        Answered(relearning, Now.AddMinutes(-5));
        AddCard(topic, Now.AddDays(-1), reps: 2, last: Now.AddDays(-4));

        var today = Build();

        Assert.Equal([relearning.Id], today.Cards.Select(c => c.CardId));
        Assert.Equal(1, today.MoreDue);
    }

    [Fact]
    public void Cards_due_after_today_and_archived_topics_stay_out()
    {
        var topic = AddTopic("Kafka");
        AddCard(topic, Midnight.AddDays(1).AddMinutes(1), reps: 1, last: Now.AddDays(-2));
        var archived = AddTopic("Old");
        archived.SetArchived(true, new FixedTime(Now));
        topics.Remove(archived); // the handler drops archived topics before building
        AddCard(archived, Now.AddDays(-1), reps: 1, last: Now.AddDays(-3));

        Assert.Empty(Build().Cards);
    }

    [Fact]
    public void The_streak_counts_days_in_a_row_up_to_yesterday_when_today_is_still_open()
    {
        var topic = AddTopic("Kafka");
        var card = AddCard(topic, Midnight.AddDays(5), reps: 3, last: Now.AddDays(-1));
        Answered(card, Now.AddDays(-1));
        Answered(card, Now.AddDays(-2));
        Answered(card, Now.AddDays(-4));

        Assert.Equal(2, Build().Streak);
        Answered(card, Now);
        Assert.Equal(3, Build().Streak);
    }
}
