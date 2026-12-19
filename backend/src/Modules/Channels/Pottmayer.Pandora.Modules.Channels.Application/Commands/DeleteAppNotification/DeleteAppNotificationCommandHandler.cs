using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.AppNotifications;
using Pottmayer.Pandora.Modules.Channels.Domain.Errors;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Channels.Application.Commands.DeleteAppNotification;

public sealed class DeleteAppNotificationCommandHandler(IUnitOfWorkFactory factory, AppNotificationPush push)
    : CommandHandlerBase<DeleteAppNotificationCommand, int>
{
    protected override async Task<Result<int>> HandleAsync(DeleteAppNotificationCommand request, CancellationToken ct)
    {
        var input = request.Input;

        var deleted = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, async (context, token) =>
        {
            var repo = context.AcquireRepository<IAppNotificationRepository>();
            var notification = await repo.FindByIdForUserAsync(input.Id, input.UserId, token);
            if (notification is null)
                return false;

            await repo.RemoveAsync(notification, token);
            return true;
        }, cancellationToken: ct);
        if (!deleted)
            return Fail(ChannelErrors.AppNotificationNotFound);

        var unread = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, (context, token) =>
            context.AcquireRepository<IAppNotificationRepository>().CountUnreadAsync(input.UserId, token), cancellationToken: ct);
        await push.DeletedAsync(input.UserId, input.Id, unread, ct);
        return Ok(unread);
    }
}
