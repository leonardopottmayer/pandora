using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Identity;

/// <summary>The rate limiter with small quotas, on a host of its own.</summary>
[Collection("Integration")]
public sealed class RateLimitingTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    // A fresh host has a fresh in-memory counter store, so earlier tests don't eat the quota.
    private WebApplicationFactory<Program> Limited(int authLimit, int apiLimit) =>
        factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Pandora:RateLimiting:Policies:auth:Quota"] = authLimit.ToString(),
                ["Pandora:RateLimiting:Policies:api:Quota"] = apiLimit.ToString(),
            })));

    [Fact]
    public async Task Sign_in_attempts_past_the_limit_get_429_with_retry_after()
    {
        using var host = Limited(authLimit: 2, apiLimit: 100);
        var client = host.CreateClient();

        for (var i = 0; i < 2; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await IdentityHelper.PostSignInAsync(client, "nobody", "wrong")).StatusCode);

        var refused = await IdentityHelper.PostSignInAsync(client, "nobody", "wrong");

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.True(refused.Headers.Contains("Retry-After"));
        Assert.Equal("\"auth\";q=2;w=60", refused.Headers.GetValues("RateLimit-Policy").Single());
        Assert.Contains("Tars.RateLimited", await refused.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Every_api_request_counts_against_the_global_limit()
    {
        using var host = Limited(authLimit: 100, apiLimit: 3);
        var client = host.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            statuses.Add((await client.GetAsync("/api/v1/identity/me")).StatusCode);

        Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
    }

    [Fact]
    public async Task An_api_key_has_a_budget_of_its_own()
    {
        using var host = Limited(authLimit: 100, apiLimit: 2);
        var user = host.CreateClient();
        await IdentityHelper.AuthenticateAsync(user, factory.ConnectionString, "alice@example.com", "alice");
        var pairing = await user.PostAsJsonAsync("/api/v1/identity/devices", new { name = "HOMELAB", platform = "windows", form = "desktop" });
        var key = (await pairing.Content.ReadFromJsonAsync<Envelope<Registration>>())!.Data.Key;
        var device = host.CreateClient();
        device.DefaultRequestHeaders.Add("X-Api-Key", key);

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 3; i++)
            statuses.Add((await device.GetAsync("/api/v1/identity/me")).StatusCode);

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
        // The owner's session counts apart (its sign-in is not under "api", so its quota is untouched).
        Assert.Equal(HttpStatusCode.OK, (await user.GetAsync("/api/v1/identity/me")).StatusCode);
    }

    private sealed record Envelope<T>(T Data);
    private sealed record Registration(string Key);
}
