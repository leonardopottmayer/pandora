using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;
using Pottmayer.Pandora.Modules.Identity.Application.Dtos;
using Pottmayer.Pandora.Modules.Identity.Domain.Entities;
using Pottmayer.Pandora.Modules.Identity.Domain.Errors;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Repositories;
using Pottmayer.Pandora.Modules.Identity.Domain.ValueObjects;
using Pottmayer.Tars.Core.Cqrs.Commands;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Data.Abstractions.UnitOfWork;

namespace Pottmayer.Pandora.Modules.Identity.Application.Commands.Devices.RegisterDevice;

/// <summary>
/// Pairs a device for the signed-in user and returns its key once. The key is a <c>desktop</c> API key
/// listing what the Files agent needs; like any key, it never does more than its owner may.
/// </summary>
public sealed class RegisterDeviceCommandHandler(IUnitOfWorkFactory factory, TimeProvider timeProvider)
    : CommandHandlerBase<RegisterDeviceCommand, DeviceRegistrationDto>
{
    // Files' keys (files.roots.read, files.scans.run), as strings: Identity does not reference Files.
    private static readonly string[] AgentPermissions = ["files.roots.read", "files.scans.run"];

    protected override async Task<Result<DeviceRegistrationDto>> HandleAsync(RegisterDeviceCommand request, CancellationToken ct)
    {
        var input = request.Input;

        if (!Device.IsValidName(input.Name)) return Fail(IdentityErrors.InvalidDeviceName);
        if (!DevicePlatform.IsSupported(input.Platform)) return Fail(IdentityErrors.InvalidDevicePlatform);
        if (!DeviceForm.IsSupported(input.Form)) return Fail(IdentityErrors.InvalidDeviceForm);

        var now = timeProvider.GetUtcNow();
        var secret = ApiKeySecrets.Generate();
        var key = ApiKey.Create(
            input.UserId, input.Name!, ApiKeyKind.Desktop, ApiKeySecrets.Hash(secret), ApiKeySecrets.Hint(secret),
            ApiKeyAccess.Listed, AgentPermissions, expiresAt: null, now);
        var device = Device.Register(
            input.UserId, input.Name!, DevicePlatform.FromValue(input.Platform!), DeviceForm.FromValue(input.Form!), key.Id, now);

        await factory.ExecuteAsync(IdentityModule.DatabaseKey, async (ctx, token) =>
        {
            await ctx.AcquireRepository<IApiKeyRepository>().AddAsync(key, token);
            await ctx.AcquireRepository<IDeviceRepository>().AddAsync(device, token);
            return true;
        }, cancellationToken: ct);

        return Ok(new DeviceRegistrationDto(DeviceDto.From(device, key), secret));
    }
}
