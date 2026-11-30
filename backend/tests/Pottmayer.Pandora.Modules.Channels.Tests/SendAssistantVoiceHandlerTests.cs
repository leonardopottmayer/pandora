using Microsoft.Extensions.Logging.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.Subscribers;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Channels.Domain.Aggregates;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Pandora.Modules.Channels.Tests.Fakes;
using Xunit;

namespace Pottmayer.Pandora.Modules.Channels.Tests;

public sealed class SendAssistantVoiceHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly FixedTimeProvider _time = new(Now);

    private static SendAssistantVoiceHandler Handler(FakeTelegramSender sender, params UserChannel[] channels) =>
        new(new FakeUnitOfWorkFactory(new FakeDataContext().Register<IUserChannelRepository>(new FakeUserChannelRepository(channels))),
            sender, NullLogger<SendAssistantVoiceHandler>.Instance);

    private UserChannel Linked(Guid userId, string chatId) => UserChannel.LinkVerified(
        userId, Channel.Telegram, NotificationAddress.Create(Channel.Telegram, chatId), "pt-BR", "{}", _time);

    [Fact]
    public async Task Sends_the_voice_note_to_the_users_chat_and_drops_it_without_one()
    {
        var userId = Guid.NewGuid();
        var sender = new FakeTelegramSender();
        var voice = new SendAssistantVoice(Guid.NewGuid(), Now, userId, "assistant", [1, 2, 3], TimeSpan.FromSeconds(4));

        await Handler(sender, Linked(userId, "123")).HandleAsync(voice);
        await Handler(sender).HandleAsync(voice);

        var sent = Assert.Single(sender.Voices);
        Assert.Equal(("assistant", "123", 3, TimeSpan.FromSeconds(4)), (sent.Bot, sent.ChatId, sent.Audio.Length, sent.Duration));
    }

    [Fact]
    public async Task A_send_failure_is_swallowed()
    {
        var userId = Guid.NewGuid();
        var sender = new FakeTelegramSender { Throw = new HttpRequestException("down") };

        await Handler(sender, Linked(userId, "123"))
            .HandleAsync(new SendAssistantVoice(Guid.NewGuid(), Now, userId, "assistant", [1], TimeSpan.FromSeconds(1)));

        Assert.Empty(sender.Voices);
    }
}
