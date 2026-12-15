using Xunit;
using Pottmayer.Pandora.Modules.Study.Application.Services;
using Pottmayer.Pandora.Modules.Study.Domain.Aggregates;

namespace Pottmayer.Pandora.Modules.Study.Tests;

public sealed class TrailsTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly FixedTime Time = new(new DateTimeOffset(2026, 12, 14, 9, 0, 0, TimeSpan.Zero));

    private static Topic New(string name, Topic? parent = null)
    {
        var topic = Topic.Create(User, new TopicSettings(name, null, null, null, 10, 100), "fsrs", "{}", Time).Value!;
        topic.MoveTo(parent?.Id, Time);
        return topic;
    }

    [Fact]
    public void A_topic_moves_anywhere_but_under_itself_or_its_subtopics()
    {
        var networks = New("Networks");
        var tcp = New("TCP", networks);
        var handshake = New("Handshake", tcp);
        var other = New("Databases");
        Topic[] all = [networks, tcp, handshake, other];

        Assert.True(Topic.CanMoveUnder(all, null, networks.Id));
        Assert.True(Topic.CanMoveUnder(all, networks.Id, null));
        Assert.True(Topic.CanMoveUnder(all, handshake.Id, other.Id));
        Assert.False(Topic.CanMoveUnder(all, networks.Id, networks.Id));
        Assert.False(Topic.CanMoveUnder(all, networks.Id, handshake.Id));
        Assert.False(Topic.CanMoveUnder(all, null, Guid.NewGuid()));
    }

    [Fact]
    public void Suggestions_skip_unnamed_entries_and_topics_that_exist()
    {
        const string reply = """
            ```json
            {"topics": [
              {"name": "UDP", "description": "Datagrams", "reason": "Pairs with TCP."},
              {"name": " tcp ", "reason": "exists"},
              {"description": "no name"},
              {"name": "QUIC", "reason": null},
              {"name": "udp", "reason": "repeated"}
            ]}
            ```
            """;

        var parsed = Trails.ParseSuggestions(reply, ["TCP"])!;

        Assert.Equal(["UDP", "QUIC"], parsed.Select(s => s.Name));
        Assert.Equal(("Datagrams", "Pairs with TCP."), (parsed[0].Description, parsed[0].Reason));
        Assert.Equal(string.Empty, parsed[1].Reason);
        Assert.Null(Trails.ParseSuggestions("Here are some ideas.", []));
    }
}
