using Microsoft.Extensions.Options;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;
using Pottmayer.Pandora.Modules.Channels.Application.Enqueue;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Channels.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Channels.Tests;

public sealed class ProcessNotifierTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.NewGuid();
    private const string Key = "career.import:1";
    private static readonly Dictionary<string, string> NoPayload = [];

    private sealed record Rig(
        ProcessNotifier Notifier, FakeAppNotificationRepository App, FakeNotificationRepository Queue,
        FakeRealtimePublisher Pushed, FakeTemplateRenderer Renderer);

    private static Rig Build(params UserChannel[] channels)
    {
        var app = new FakeAppNotificationRepository();
        var queue = new FakeNotificationRepository();
        var ctx = new FakeDataContext()
            .Register<IAppNotificationRepository>(app)
            .Register<INotificationRepository>(queue)
            .Register<IUserChannelRepository>(new FakeUserChannelRepository(channels))
            .Register<INotificationPreferenceRepository>(new FakeNotificationPreferenceRepository())
            .Register<IUserNotificationSettingRepository>(new FakeUserNotificationSettingRepository([]));
        var factory = new FakeUnitOfWorkFactory(ctx);
        var time = new FixedTimeProvider(Now);
        var renderer = new FakeTemplateRenderer();
        var pushed = new FakeRealtimePublisher();
        var writer = new AppNotificationWriter(factory, renderer, new FakeUserPreferencesReader("pt-BR"), new AppNotificationPush(pushed), time);
        var notifier = new ProcessNotifier(
            writer, new DeliveryTargets(factory, new FakeEffectiveTimeZoneResolver("UTC"), time),
            new NotificationEnqueuer(factory, renderer, time),
            Options.Create(new ChannelsOptions { AppBaseUrl = "https://pandora.example/" }));
        return new Rig(notifier, app, queue, pushed, renderer);
    }

    private static UserChannel Email() =>
        UserChannel.LinkVerified(User, Channel.Email, NotificationAddress.Create(Channel.Email, "a@example.com"), "en", "{}",
            new FixedTimeProvider(Now));

    [Fact]
    public async Task A_process_is_one_row_that_changes_in_place()
    {
        var rig = Build(Email());

        await rig.Notifier.StartAsync(User, "career.import", Key, "channel-test", NoPayload, "/carreira", steps: 3);
        await rig.Notifier.StepAsync(User, Key, "channel-test", NoPayload, step: 2);
        var row = Assert.Single(rig.App.Items);
        Assert.Equal(AppNotificationState.Running, row.State);
        Assert.Equal(2, row.Step);
        Assert.Equal(3, row.Steps);
        Assert.Empty(rig.Queue.Added); // steps stay in the app

        row.MarkRead(Now);
        await rig.Notifier.FinishAsync(User, Key, succeeded: true, "channel-test", NoPayload);

        Assert.Single(rig.App.Items);
        Assert.Equal(AppNotificationState.Done, row.State);
        Assert.False(row.IsRead); // the outcome shows up as new
        Assert.Equal("/carreira", row.Link);
        Assert.Equal(3, rig.Pushed.Published.Count);
        Assert.All(rig.Pushed.Published, p => Assert.Equal(AppNotificationPush.Changed, p.Type));
    }

    [Fact]
    public async Task The_end_goes_to_email_with_an_absolute_link_and_never_back_to_the_app()
    {
        var rig = Build(Email());
        await rig.Notifier.StartAsync(User, "career.import", Key, "channel-test", NoPayload, "/carreira/caixa");

        await rig.Notifier.FinishAsync(User, Key, succeeded: false, "channel-test", NoPayload);

        var sent = Assert.Single(rig.Queue.Added);
        Assert.Equal(Channel.Email, sent.Channel);
        var emailCall = Assert.Single(rig.Renderer.Calls, c => c.Channel == Channel.Email);
        Assert.Equal("https://pandora.example/carreira/caixa", emailCall.Payload["link"]);
        Assert.Equal(AppNotificationState.Failed, Assert.Single(rig.App.Items).State);
    }

    [Fact]
    public async Task Starting_again_resets_the_same_row()
    {
        var rig = Build();
        await rig.Notifier.StartAsync(User, "career.import", Key, "channel-test", NoPayload);
        await rig.Notifier.FinishAsync(User, Key, succeeded: false, "channel-test", NoPayload);

        await rig.Notifier.StartAsync(User, "career.import", Key, "channel-test", NoPayload, steps: 2);

        var row = Assert.Single(rig.App.Items);
        Assert.Equal(AppNotificationState.Running, row.State);
        Assert.Null(row.Step);
    }

    [Fact]
    public async Task A_process_never_started_is_ignored()
    {
        var rig = Build(Email());

        await rig.Notifier.StepAsync(User, Key, "channel-test", NoPayload);
        await rig.Notifier.FinishAsync(User, Key, succeeded: true, "channel-test", NoPayload);

        Assert.Empty(rig.App.Items);
        Assert.Empty(rig.Queue.Added);
        Assert.Empty(rig.Pushed.Published);
    }
}
