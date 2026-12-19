using Pottmayer.Pandora.Modules.Channels.Abstractions;
using Pottmayer.Pandora.Modules.Channels.Application.Dtos;
using Pottmayer.Pandora.Modules.Channels.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Channels.Application.Queries.GetAppNotifications;

public sealed class GetAppNotificationsQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetAppNotificationsQuery, AppNotificationPageDto>
{
    private const int DefaultTake = 20;
    private const int MaxTake = 100;

    protected override async Task<Result<AppNotificationPageDto>> HandleAsync(
        GetAppNotificationsQuery request, CancellationToken cancellationToken)
    {
        var input = request.Input;
        var take = input.Take is <= 0 or > MaxTake ? DefaultTake : input.Take;

        var page = await factory.ExecuteAsync(ChannelsModule.DatabaseKey, async (context, ct) =>
        {
            var repo = context.AcquireRepository<IAppNotificationRepository>();
            var items = await repo.GetPageAsync(input.UserId, input.Before, take, ct);
            var unread = await repo.CountUnreadAsync(input.UserId, ct);
            return new AppNotificationPageDto([.. items.Select(AppNotificationDto.From)], unread);
        }, cancellationToken: cancellationToken);

        return Ok(page);
    }
}
