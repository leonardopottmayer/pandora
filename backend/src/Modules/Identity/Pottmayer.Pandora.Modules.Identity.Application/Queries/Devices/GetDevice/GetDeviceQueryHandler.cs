using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Tars.Core.Cqrs.Queries;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Queries.Devices.GetDevice;

public sealed class GetDeviceQueryHandler(IUnitOfWorkFactory factory)
    : QueryHandlerBase<GetDeviceQuery, DeviceDto>
{
    protected override async Task<Result<DeviceDto>> HandleAsync(GetDeviceQuery request, CancellationToken cancellationToken)
    {
        var dto = await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, ct) =>
        {
            var device = await ctx.AcquireRepository<IDeviceRepository>().GetByIdAsync(request.Input.DeviceId, ct);
            if (device is not { IsActive: true }) return null;

            var key = await ctx.AcquireRepository<IApiKeyRepository>().GetByIdAsync(device.ApiKeyId, ct);
            return key is null ? null : DeviceDto.From(device, key);
        }, cancellationToken: cancellationToken);

        return dto is not null ? Ok(dto) : Fail(IdentityErrors.DeviceNotFound);
    }
}
