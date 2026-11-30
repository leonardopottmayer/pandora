using Microsoft.Extensions.Logging;
using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Contracts;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Channels.Domain.ValueObjects;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;
using Pottmayer.Tars.Messaging.Abstractions;

namespace Pottmayer.Pandora.Modules.Channels.Application.Subscribers;

/// <summary>
/// Delivers the assistant's spoken reply as a voice note on the bot the user is talking to, to the chat of
/// their linked Telegram channel. Best-effort like <see cref="SendAssistantReplyHandler"/>: the text already
/// went, so a failed note is logged, never retried.
/// </summary>
public sealed class SendAssistantVoiceHandler(
    IUnitOfWorkFactory factory,
    ITelegramSender sender,
    ILogger<SendAssistantVoiceHandler> logger)
    : IIntegrationEventHandler<SendAssistantVoice>
{
    public async Task HandleAsync(SendAssistantVoice @event, CancellationToken cancellationToken = default)
    {
        var address = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, async (context, token) =>
            (await context.AcquireRepository<IUserChannelRepository>().FindAsync(@event.UserId, Channel.Telegram, token))?.Address.Value,
            cancellationToken: cancellationToken);
        if (address is null)
        {
            logger.LogWarning("No Telegram chat linked for user {UserId}; dropping assistant voice note.", @event.UserId);
            return;
        }

        try
        {
            await sender.SendVoiceAsync(@event.Bot, address, @event.Audio, @event.Duration, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Failed to send assistant voice note to user {UserId} via bot {Bot}.", @event.UserId, @event.Bot);
        }
    }
}
