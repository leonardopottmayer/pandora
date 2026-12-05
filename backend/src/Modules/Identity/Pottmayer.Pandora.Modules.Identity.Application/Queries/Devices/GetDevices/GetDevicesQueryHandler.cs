using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.Devices.GetDevices;

public sealed class GetDevicesQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetDevicesQuery, IReadOnlyList<DeviceDto>>
{
    protected override async Task<Result<IReadOnlyList<DeviceDto>>> HandleAsync(GetDevicesQuery request, CancellationToken cancellationToken)
    {
        var dtos = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, ct) =>
        {
            var devices = await ctx.AcquireRepository<IDeviceRepository>().ListActiveByUserAsync(request.Input.UserId, ct);
            var keys = (await ctx.AcquireRepository<IApiKeyRepository>().ListActiveByUserAsync(request.Input.UserId, ct))
                .ToDictionary(k => k.Id);

            return devices
                .Where(d => keys.ContainsKey(d.ApiKeyId))
                .Select(d => DeviceDto.From(d, keys[d.ApiKeyId]))
                .ToList();
        }, cancellationToken: cancellationToken);

        return Ok(dtos);
    }
}
