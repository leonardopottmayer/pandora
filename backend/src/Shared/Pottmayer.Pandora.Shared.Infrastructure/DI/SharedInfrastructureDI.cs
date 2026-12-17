using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using Pottmayer.Pandora.Shared.Domain;
using Pottmayer.Pandora.Shared.Domain.Images;
using Pottmayer.Pandora.Shared.Infrastructure.Images;
using Pottmayer.Tars.Caching.DI;
using Pottmayer.Tars.Caching.Memory.DI;
using Pottmayer.Tars.Caching.Memory.Options;
using Pottmayer.Tars.Observability.AspNetCore.DI;
using Pottmayer.Tars.Observability.DI;
using Pottmayer.Tars.Observability.Options;
using Pottmayer.Tars.UserContext.AspNetCore.DI;
using Pottmayer.Tars.UserContext.DI;

namespace Pottmayer.Pandora.Shared.Infrastructure.DI;

public static class SharedInfrastructureDI
{
    public static IHostApplicationBuilder AddPandoraSharedInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.TryAddSingleton(TimeProvider.System);
        // Reads and resizes uploaded images, for every module that takes them (Notes media, Whiteboards images).
        builder.Services.TryAddSingleton<IImageProcessor, ImageSharpProcessor>();
        builder.Services.AddUserContext();
        builder.AddObservability();
        builder.AddCache();

        return builder;
    }

    /// <summary>
    /// The in-memory <c>ICacheStore</c> (Pandora runs one instance), shared by every tars piece that caches:
    /// today the permission checker. Options from <c>Tars:Caching:Memory</c>; the defaults need no config.
    /// </summary>
    private static IHostApplicationBuilder AddCache(this IHostApplicationBuilder builder)
    {
        builder.AddTarsMemoryCachingOptions();
        builder.Services.AddTarsCacheKeyBuilder<MemoryCachingOptions>();
        builder.Services.AddMemoryCache();
        builder.Services.AddTarsMemoryCacheProvider();

        return builder;
    }

    /// <summary>
    /// OpenTelemetry traces + metrics and native <c>ILogger</c> logging, all over OTLP. Gated by
    /// <c>Tars:Observability:Enabled</c> so a host without a collector can turn it off. The
    /// correlation-id middleware is wired separately in the pipeline via <c>UseTarsCorrelationId</c>.
    /// </summary>
    private static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder)
    {
        builder.AddTarsObservabilityOptions();

        var options = builder.Configuration
            .GetSection(ObservabilityOptions.SectionName).Get<ObservabilityOptions>() ?? new ObservabilityOptions();
        if (!options.Enabled)
            return builder;

        var serviceName = string.IsNullOrWhiteSpace(options.ServiceName)
            ? builder.Environment.ApplicationName
            : options.ServiceName;

        builder.Services.AddTarsObservabilityResource(serviceName, options.ServiceVersion);

        builder.Services.AddTarsTracing();
        builder.Services.AddTarsAspNetCoreTracing();
        builder.Services.AddTarsHttpClientTracing();
        builder.Services.AddTarsTracingOtlpExporter(options.OtlpEndpoint);

        builder.Services.AddTarsMetrics();
        builder.Services.AddTarsAspNetCoreMetrics();
        builder.Services.AddTarsHttpClientMetrics();
        builder.Services.AddTarsRuntimeMetrics();
        // Pandora's own module meters (e.g. Channels' queue/dispatch metrics). Mirrors the tars
        // wildcard: any module that names its Meter "Pottmayer.Pandora.*" is captured, no per-module
        // wiring here. The OTLP exporter below carries these too.
        builder.Services.AddOpenTelemetry().WithMetrics(metrics => metrics.AddMeter("Pottmayer.Pandora.*"));
        builder.Services.AddTarsMetricsOtlpExporter(options.OtlpEndpoint);

        builder.Services.AddTarsLogging();
        builder.Services.AddTarsLoggingOtlpExporter(options.OtlpEndpoint);

        return builder;
    }

    private static IServiceCollection AddUserContext(this IServiceCollection services)
    {
        services.AddTarsUserContextAccessor();
        services.AddTarsCurrentPrincipalAccessor();
        services.AddTarsClaimsUserResolver<UserData>();
        services.AddTarsDefaultUserContextFactory<UserData>();
        services.AddTarsUserContextAccessor<UserData>();

        return services;
    }
}
