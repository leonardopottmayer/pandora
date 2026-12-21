using Asp.Versioning;
using Microsoft.AspNetCore.HttpOverrides;
using Pottmayer.Pandora.Host;
using Pottmayer.Pandora.Host.Localization;
using Pottmayer.Pandora.Host.Mcp;
using Pottmayer.Pandora.Host.OpenApi;
using Pottmayer.Pandora.Host.RateLimiting;
using Pottmayer.Pandora.Modules.Identity.Application.DI;
using Pottmayer.Pandora.Modules.Identity.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Identity.Persistence.DI;
using Pottmayer.Pandora.Modules.Identity.Presentation.DI;
using Pottmayer.Pandora.Modules.Channels.Application.DI;
using Pottmayer.Pandora.Modules.Channels.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Channels.Persistence.DI;
using Pottmayer.Pandora.Modules.Channels.Presentation.DI;
using Pottmayer.Pandora.Modules.Finances.Application.DI;
using Pottmayer.Pandora.Modules.Finances.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Finances.Persistence.DI;
using Pottmayer.Pandora.Modules.Finances.Presentation.DI;
using Pottmayer.Pandora.Modules.Notes.Application.DI;
using Pottmayer.Pandora.Modules.Notes.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Notes.Persistence.DI;
using Pottmayer.Pandora.Modules.Notes.Presentation.DI;
using Pottmayer.Pandora.Modules.Agenda.Application.DI;
using Pottmayer.Pandora.Modules.Agenda.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Agenda.Persistence.DI;
using Pottmayer.Pandora.Modules.Agenda.Presentation.DI;
using Pottmayer.Pandora.Modules.Goals.Application.DI;
using Pottmayer.Pandora.Modules.Goals.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Goals.Persistence.DI;
using Pottmayer.Pandora.Modules.Goals.Presentation.DI;
using Pottmayer.Pandora.Modules.Study.Application.DI;
using Pottmayer.Pandora.Modules.Study.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Study.Persistence.DI;
using Pottmayer.Pandora.Modules.Study.Presentation.DI;
using Pottmayer.Pandora.Modules.Career.Application.DI;
using Pottmayer.Pandora.Modules.Career.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Career.Persistence.DI;
using Pottmayer.Pandora.Modules.Career.Presentation.DI;
using Pottmayer.Pandora.Modules.Projects.Application.DI;
using Pottmayer.Pandora.Modules.Projects.Persistence.DI;
using Pottmayer.Pandora.Modules.Projects.Presentation.DI;
using Pottmayer.Pandora.Modules.Whiteboards.Application.DI;
using Pottmayer.Pandora.Modules.Whiteboards.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Whiteboards.Persistence.DI;
using Pottmayer.Pandora.Modules.Whiteboards.Presentation.DI;
using Pottmayer.Pandora.Modules.Integrations.Application.DI;
using Pottmayer.Pandora.Modules.Integrations.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Integrations.Persistence.DI;
using Pottmayer.Pandora.Modules.Integrations.Presentation.DI;
using Pottmayer.Pandora.Modules.Assistant.Application.DI;
using Pottmayer.Pandora.Modules.Assistant.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Assistant.Persistence.DI;
using Pottmayer.Pandora.Modules.Assistant.Presentation.DI;
using Pottmayer.Pandora.Modules.Communications.Application.DI;
using Pottmayer.Pandora.Modules.Communications.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Communications.Persistence.DI;
using Pottmayer.Pandora.Modules.Communications.Presentation.DI;
using Pottmayer.Pandora.Modules.Files.Application.DI;
using Pottmayer.Pandora.Modules.Files.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Files.Persistence.DI;
using Pottmayer.Pandora.Modules.Files.Presentation.DI;
using Pottmayer.Pandora.Modules.Radar.Application.DI;
using Pottmayer.Pandora.Modules.Radar.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Radar.Persistence.DI;
using Pottmayer.Pandora.Modules.Radar.Presentation.DI;
using Pottmayer.Pandora.Modules.Admin.Application.DI;
using Pottmayer.Pandora.Modules.Admin.Infrastructure.DI;
using Pottmayer.Pandora.Modules.Admin.Persistence.DI;
using Pottmayer.Pandora.Modules.Admin.Presentation.DI;
using Pottmayer.Pandora.Shared.Infrastructure.DI;
using Pottmayer.Pandora.Shared.Persistence.DI;
using Pottmayer.Tars.Core.Localization.DI;
using Pottmayer.Tars.Observability.AspNetCore.DI;
using Pottmayer.Tars.UserContext.AspNetCore;
using Pottmayer.Tars.Web.Http.AspNetCore.DI;
using Pottmayer.Tars.Web.Http.DI;
using Pottmayer.Tars.Web.Http.Idempotency.AspNetCore.DI;
using Pottmayer.Pandora.Host.Idempotency;
using Pottmayer.Tars.Web.Http.Health.AspNetCore.DI;
using Pottmayer.Tars.Data.Relational.HealthChecks;
using Pottmayer.Pandora.Modules.Identity.Abstractions;
using Pottmayer.Tars.Web.Http.RateLimiting.AspNetCore.DI;
using Pottmayer.Tars.Web.Realtime.AspNetCore.DI;
using Pottmayer.Tars.Web.Realtime.DI;

var builder = WebApplication.CreateBuilder(args);

// Every registered service must be buildable in every environment, not only in Development: a missing
// registration (a TimeProvider, a store) stops the app here instead of failing on the first request.
builder.Host.UseDefaultServiceProvider(o => { o.ValidateOnBuild = true; o.ValidateScopes = true; });

// Shared (registers observability too — see AddPandoraSharedInfrastructure)
builder.AddPandoraSharedInfrastructure();
builder.AddPandoraSharedPersistence();

// Modules
builder.Services.AddIdentityPersistence();
builder.AddIdentityInfrastructure();
builder.Services.AddIdentityApplication();

builder.Services.AddChannelsPersistence();
builder.AddChannelsInfrastructure();
builder.Services.AddChannelsApplication();

builder.Services.AddFinancesPersistence();
builder.AddFinancesInfrastructure();
builder.Services.AddFinancesApplication();

builder.Services.AddNotesPersistence();
builder.AddNotesInfrastructure();
builder.Services.AddNotesApplication();

builder.Services.AddAgendaPersistence();
builder.AddAgendaInfrastructure();
builder.Services.AddAgendaApplication();

builder.Services.AddIntegrationsPersistence();
builder.AddIntegrationsInfrastructure();
builder.Services.AddIntegrationsApplication();

builder.Services.AddAssistantPersistence();
builder.AddAssistantInfrastructure();
builder.Services.AddAssistantApplication();

builder.Services.AddCommunicationsPersistence();
builder.AddCommunicationsInfrastructure();
builder.Services.AddCommunicationsApplication();

builder.Services.AddFilesPersistence();
builder.AddFilesInfrastructure();
builder.Services.AddFilesApplication();

builder.Services.AddAdminPersistence();
builder.AddAdminInfrastructure();
builder.Services.AddAdminApplication();

builder.Services.AddGoalsPersistence();
builder.AddGoalsInfrastructure();
builder.Services.AddGoalsApplication();
builder.Services.AddStudyPersistence();
builder.AddStudyInfrastructure();
builder.Services.AddStudyApplication();

builder.Services.AddCareerPersistence();
builder.AddCareerInfrastructure();
builder.Services.AddCareerApplication();

builder.Services.AddRadarPersistence();
builder.AddRadarInfrastructure();
builder.Services.AddRadarApplication();

builder.Services.AddProjectsPersistence();
builder.Services.AddProjectsApplication();

builder.Services.AddWhiteboardsPersistence();
builder.Services.AddWhiteboardsInfrastructure();
builder.Services.AddWhiteboardsApplication();

// The monolith's messaging transport — the in-process transactional outbox, wired in one place.
// Registered after the modules so every contract assembly and database key is known.
builder.AddPandoraOutbox();

// Web HTTP
builder.Services.AddTarsLocalization();
builder.Services.AddPandoraLocalization();
builder.Services.AddFinancesLocalization();
builder.Services.AddTarsProblemDetails();
// Successes keep the { success, data } envelope the clients read; errors are Problem Details (RFC 9457).
builder.AddTarsWebHttpOptions();
builder.AddTarsWebHttpAspNetCoreOptions();
builder.Services.AddTarsDefaultWrapDecisionService();
builder.Services.AddTarsResponseWrapperResultFilter();
builder.Services.AddTarsResponseWrapperMvcOptionsSetup();
// Decimals and longs as strings, enums in kebab-case (Tars spec/json.md).
builder.Services.AddTarsJsonConventions();

// Idempotency-Key on signed-in writes, kept 24 h in the Tars cache (see IdempotencyRegistration).
builder.AddTarsIdempotencyOptions();

// Health checks for Docker and the homelab: /health/live answers while the process runs, /health/ready also needs
// the database. Every module shares one database, so Identity's connection stands for all of them.
builder.Services.AddTarsHealthChecks()
    .AddTarsRelationalDataCheck(IdentityModule.DatabaseKey);

// Rate limiting: every /api request, the auth endpoints, the Assistant and MCP (see RateLimitingRegistration).
builder.AddPandoraRateLimiting();

// Presentation
builder.Services.AddControllers()
                .AddIdentityPresentationPart()
                .AddChannelsPresentationPart()
                .AddFinancesPresentationPart()
                .AddNotesPresentationPart()
                .AddAgendaPresentationPart()
                .AddIntegrationsPresentationPart()
                .AddAssistantPresentationPart()
                .AddCommunicationsPresentationPart()
                .AddFilesPresentationPart()
                .AddAdminPresentationPart()
                .AddGoalsPresentationPart()
                .AddStudyPresentationPart()
                .AddCareerPresentationPart()
                .AddRadarPresentationPart()
                .AddProjectsPresentationPart()
                .AddWhiteboardsPresentationPart();

// API Versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("X-Api-Version"));
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// API reference: the OpenAPI document, Scalar and Swagger UI under /api/docs.
builder.Services.AddPandoraOpenApi();

// MCP server: the modules' tools for agents, under /api/mcp with an API key.
builder.Services.AddPandoraMcp();

// Server push to the signed-in tabs (the bell): one instance, so the in-memory backplane and replay store.
builder.AddTarsRealtimeOptions();
builder.Services.AddTarsRealtimeHub();
builder.Services.AddTarsRealtimeBackplaneSubscription();
builder.Services.AddTarsInMemoryRealtimeBackplane();
builder.Services.AddTarsMemoryRealtimeReplayStore();

// Forwarded headers (running behind a reverse proxy: nginx now, Cloudflare in phase 2).
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // The proxy is not on a fixed address inside the Docker network; trust it.
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    // How many proxies append to X-Forwarded-For: 1 for the bundled nginx. The client IP (what rate
    // limiting counts by) is the entry that many hops from the end; one more proxy in front (Cloudflare,
    // Traefik) needs 2, or every user would share that proxy's address.
    options.ForwardLimit = builder.Configuration.GetValue("Pandora:ReverseProxy:ForwardLimit", 1);
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("PandoraClient", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy.SetIsOriginAllowed(_ => true);
        }
        else
        {
            var origins = builder.Configuration.GetSection("Pandora:Cors:AllowedOrigins").Get<string[]>();
            if (origins is { Length: > 0 })
                policy.WithOrigins(origins);
        }

        policy.AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .WithExposedHeaders("Authorization");
    });
});

var app = builder.Build();

// Must run first so downstream middleware sees the real scheme/host.
app.UseForwardedHeaders();

// Correlation id early, so every downstream log and span inherits it.
if (builder.Configuration.GetValue("Tars:Observability:Enabled", true))
    app.UseTarsCorrelationId();

// Localization
app.UseRequestLocalization(options =>
{
    var supported = new[] { "en", "pt-BR" };
    options.SetDefaultCulture("en")
           .AddSupportedCultures(supported)
           .AddSupportedUICultures(supported);
});

// Middleware
// HTTPS is terminated by the reverse proxy in container/prod; only redirect
// where Kestrel actually serves HTTPS (local dev).
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("PandoraClient");

app.UseAuthentication();
app.UseIdentityApiKeyUsageLog();
// After authentication, so the per-user limits know the user.
app.UseTarsRateLimiting();
// After authentication, so a kept answer belongs to its user.
app.UseTarsIdempotency();
app.UseAuthorization();
app.UseTarsUserContext();

// Controllers
app.MapControllers().WithPandoraRateLimit().WithPandoraIdempotency();
// The event stream every signed-in tab keeps open (docs/modules/channels: the bell).
app.MapTarsServerSentEvents("/api/v1/events");
app.MapPandoraApiDocs();
app.MapPandoraMcp();
app.MapTarsHealthChecks();

app.Run();

public partial class Program { }
