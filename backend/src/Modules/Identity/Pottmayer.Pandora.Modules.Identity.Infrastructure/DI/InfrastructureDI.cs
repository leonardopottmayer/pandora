using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Pandora.Modules.Identity.Application.ApiKeys;
using Pottmayer.Pandora.Modules.Identity.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Identity.Infrastructure.Jobs;
using Pottmayer.Pandora.Modules.Identity.Infrastructure.Security;
using Pottmayer.Pandora.Modules.Identity.Infrastructure.Stores;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Pottmayer.Tars.Security.Identity.Abstractions.Contracts;
using Pottmayer.Tars.Security.Identity.Abstractions.Stores;
using Pottmayer.Tars.Security.Identity.AspNetCore.DI;
using Pottmayer.Tars.Security.Identity.DI;
using Pottmayer.Tars.Security.Passkeys.DI;
using Pottmayer.Tars.Security.Passkeys.Fido2.DI;
using Pottmayer.Pandora.Modules.Identity.Application.Options;
using Pottmayer.Tars.Security.DataProtection.DI;
using Pottmayer.Tars.Security.Totp.DI;
using Pottmayer.Tars.Security.Totp.OtpNet.DI;

namespace Pottmayer.Pandora.Modules.Identity.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IHostApplicationBuilder AddIdentityInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.AddIdentityOptions();
        builder.Services.AddScoped<IPasswordHasher, Argon2PasswordHasher>();
        builder.Services.AddRefreshTokenStore();
        builder.Services.AddIdentityTokenServices();
        builder.Services.AddIdentityAuthentication();
        builder.Services.AddDeviceAuthorization();
        builder.AddPasskeys();
        builder.AddTotp();
        builder.Services.AddHostedService<RefreshTokenPurgeBackgroundService>();

        return builder;
    }

    /// <summary>
    /// Records every request made with an API key (<see cref="ApiKeyUsageMiddleware"/>). Goes right after
    /// authentication, before the rate limiter, so refused requests are recorded too.
    /// </summary>
    public static IApplicationBuilder UseIdentityApiKeyUsageLog(this IApplicationBuilder app) =>
        app.UseMiddleware<ApiKeyUsageMiddleware>();

    private static IHostApplicationBuilder AddIdentityOptions(this IHostApplicationBuilder builder)
    {
        builder.AddTarsIdentityOptions();
        builder.AddTarsIdentityAspNetCoreOptions();

        return builder;
    }

    /// <summary>
    /// Passkeys with the Tars rules and the Fido2NetLib engine. Ceremonies stay in memory: Pandora is one instance,
    /// and a restart only means trying again.
    /// </summary>
    private static IHostApplicationBuilder AddPasskeys(this IHostApplicationBuilder builder)
    {
        builder.AddTarsPasskeysOptions(sectionName: PasskeysSectionName);
        builder.Services.AddTarsPasskeys();
        builder.Services.AddTarsPasskeysInMemoryCeremonyStore();
        builder.Services.AddTarsPasskeysFido2();

        return builder;
    }

    private const string PasskeysSectionName = "Pandora:Identity:Passkeys";

    /// <summary>
    /// The authenticator app (TOTP) with the Tars rules and the Otp.NET engine. The options (issuer, recovery code
    /// count) come from Identity's MFA section; the secret is protected with the Tars data protection key
    /// (<c>Tars:Security:DataProtection</c>, the one Integrations uses too).
    /// </summary>
    private static IHostApplicationBuilder AddTotp(this IHostApplicationBuilder builder)
    {
        builder.AddTarsTotpOptions(sectionName: MfaOptions.SectionName);
        builder.Services.AddTarsTotp();
        builder.Services.AddTarsTotpOtpNet();
        builder.AddTarsDataProtectionOptions();
        builder.Services.AddTarsSecretProtector();
        return builder;
    }

    private static IServiceCollection AddRefreshTokenStore(this IServiceCollection services)
    {
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();

        return services;
    }

    private static IServiceCollection AddIdentityTokenServices(this IServiceCollection services)
    {
        services.AddTarsIdentityJwtTokenIssuer();
        services.AddTarsIdentityJwtTokenValidator();
        services.AddTarsIdentityRefreshTokenService();
        services.AddTarsIdentityTokenRevocationService();
        services.AddTarsIdentityTokenDeliveryPolicy();
        services.AddTarsIdentityAspNetCoreTokenTransport();
        services.AddTarsIdentityAspNetCoreJwtBearer();
        services.AddTarsIdentityInMemoryTokenRevocationStore();

        return services;
    }

    private const string SessionOrApiKeyScheme = "SessionOrApiKey";
    private const string ApiKeyHeader = "X-Api-Key";

    private static IServiceCollection AddIdentityAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = SessionOrApiKeyScheme;
            options.DefaultChallengeScheme    = SessionOrApiKeyScheme;
            options.DefaultSignInScheme       = IdentityJwtBearerExtensions.DefaultJwtScheme;
        })
        // A plain [Authorize] accepts a session or an API key: the key's permissions decide what it reaches.
        // Endpoints that must stay with the session name the JWT scheme (api-keys.md §5.3).
        .AddPolicyScheme(SessionOrApiKeyScheme, SessionOrApiKeyScheme, options =>
            options.ForwardDefaultSelector = http => http.Request.Headers.ContainsKey(ApiKeyHeader)
                ? DeviceAuthorization.Scheme
                : IdentityJwtBearerExtensions.DefaultJwtScheme)
        .AddJwtBearer(IdentityJwtBearerExtensions.DefaultJwtScheme, options =>
        {
            options.ConfigureTarsIdentityJwtBearerEvents();
            options.ConfigureTarsIdentityProblemResponses(
                unauthorizedError: Error.Unauthorized("Identity.NotAuthenticated", "Authentication required."),
                forbiddenError:    Error.Forbidden("Identity.AccessDenied", "Access denied."));
        })
        .AddTarsIdentityApiKey(DeviceAuthorization.Scheme);

        services.AddAuthorization();

        return services;
    }

    private static IServiceCollection AddDeviceAuthorization(this IServiceCollection services)
    {
        services.AddScoped<IApiKeyValidator, ApiKeyValidator>();
        services.AddSingleton<IAuthorizationPolicyProvider, DevicePolicyProvider>();

        return services;
    }
}
