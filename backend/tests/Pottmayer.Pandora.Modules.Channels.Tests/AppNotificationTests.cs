using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Channels.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Channels.Tests;

public sealed class AppNotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly FixedTimeProvider Time = new(Now);

    [Fact]
    public void A_message_has_no_process_state()
    {
        var n = AppNotification.Message(Guid.NewGuid(), Guid.NewGuid(), "agenda.reminder", "T", "B", null, Time);

        Assert.Null(n.ProcessKey);
        Assert.Null(n.State);
        Assert.False(n.IsRead);
    }

    [Fact]
    public void A_step_keeps_the_read_state_and_the_end_marks_it_unread()
    {
        var n = AppNotification.Process(Guid.NewGuid(), "career.import", "k", "T", "B", "/a", 3, Time);
        n.MarkRead(Now);

        n.Advance("T2", "step 2", 2);
        Assert.True(n.IsRead);

        n.Finish(succeeded: true, "Done", "14 drafts", link: null);
        Assert.False(n.IsRead);
        Assert.Equal(AppNotificationState.Done, n.State);
        Assert.Equal("/a", n.Link); // no new link keeps the one from the start
    }

    [Fact]
    public void Marking_read_twice_keeps_the_first_time()
    {
        var n = AppNotification.Message(Guid.NewGuid(), Guid.NewGuid(), "c", "T", "B", null, Time);
        n.MarkRead(Now);
        n.MarkRead(Now.AddHours(1));

        Assert.Equal(Now, n.ReadAt);
    }
}
