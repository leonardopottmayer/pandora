using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pottmayer.Pandora.Modules.Radar.Abstractions;
using Pottmayer.Pandora.Modules.Radar.Domain.Ports.Services;
using Pottmayer.Pandora.Modules.Radar.Infrastructure.Jobs;
using Pottmayer.Pandora.Modules.Radar.Infrastructure.Plugins;

namespace Pottmayer.Pandora.Modules.Radar.Infrastructure.DI;

public static class InfrastructureDI
{
    public static IHostApplicationBuilder AddRadarInfrastructure(this IHostApplicationBuilder builder)
    {
        builder.Services.Configure<RadarOptions>(builder.Configuration.GetSection(RadarOptions.SectionName));

        // One class per plugin (spec §3.1); RadarPlugins finds them by key.
        builder.Services.AddHttpClient<IRadarPlugin, RssPlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IRadarPlugin, YouTubePlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IRadarPlugin, MediumPlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IRadarPlugin, GitHubReleasesPlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IRadarPlugin, RedditPlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IRadarPlugin, GoogleNewsPlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IRadarPlugin, HackerNewsPlugin>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);
        builder.Services.AddHttpClient<IYouTubeSubscriptions, YouTubeSubscriptions>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);

        builder.Services.AddHttpClient<IContentReader, ContentReader>(FeedHttp.Configure).ConfigurePrimaryHttpMessageHandler(FeedHttp.Handler);

        builder.Services.AddHostedService<RadarFetchBackgroundService>();
        builder.Services.AddHostedService<RadarScoreBackgroundService>();
        builder.Services.AddHostedService<RadarDeliverBackgroundService>();
        builder.Services.AddHostedService<RadarCleanupBackgroundService>();
        return builder;
    }
}
