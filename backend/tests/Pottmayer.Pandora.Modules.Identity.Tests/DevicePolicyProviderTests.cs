using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Infrastructure.Security;
using Xunit;

namespace Pottmayer.Pandora.Modules.Identity.Tests;

/// <summary>The device policy a module names on its endpoints: a paired device's key, never a session.</summary>
public sealed class DevicePolicyProviderTests
{
    private static IAuthorizationService NewAuthorizationService()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, DevicePolicyProvider>();
        return services.BuildServiceProvider().GetRequiredService<IAuthorizationService>();
    }

    private static ClaimsPrincipal Device() => new(new ClaimsIdentity(
        [new Claim(DeviceAuthorization.DeviceIdClaim, Guid.NewGuid().ToString())],
        DeviceAuthorization.Scheme));

    private static ClaimsPrincipal SessionUser() =>
        new(new ClaimsIdentity([new Claim("Id", Guid.NewGuid().ToString())], "Bearer"));

    [Fact]
    public async Task Device_policy_admits_any_device_but_not_a_session()
    {
        var auth = NewAuthorizationService();

        Assert.True((await auth.AuthorizeAsync(Device(), DeviceAuthorization.Policy)).Succeeded);
        Assert.False((await auth.AuthorizeAsync(SessionUser(), DeviceAuthorization.Policy)).Succeeded);
    }
}
