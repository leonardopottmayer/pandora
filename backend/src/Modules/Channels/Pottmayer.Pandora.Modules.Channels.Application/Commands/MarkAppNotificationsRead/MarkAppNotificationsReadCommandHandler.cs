using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Channels.Application.Commands.MarkAppNotificationsRead;

/// <summary>Ids that are not the user's, or already read, are skipped; the other tabs hear the new count.</summary>
public sealed class MarkAppNotificationsReadCommandHandler(
    IUnitOfWorkFactory factory, AppNotificationPush push, TimeProvider timeProvider)
    : CommandHandlerBase<MarkAppNotificationsReadCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(MarkAppNotificationsReadCommand request, CancellationToken ct)
    {
        var input = request.Input;
        var now = timeProvider.GetUtcNow();

        await factory.ExecuteAsync(ChannelsModule.DatabaseKey, async (context, token) =>
        {
            var repo = context.AcquireRepository<IAppNotificationRepository>();
            foreach (var notification in await repo.GetUnreadAsync(input.UserId, input.Ids, token))
            {
                notification.MarkRead(now);
                await repo.UpdateAsync(notification, token);
            }

            return true;
        }, cancellationToken: ct);

        var unread = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, (context, token) =>
            context.AcquireRepository<IAppNotificationRepository>().CountUnreadAsync(input.UserId, token), cancellationToken: ct);
        await push.ReadAsync(input.UserId, input.Ids, unread, ct);
        return Ok(unread);
    }
}
