using System.Net;
using System.Net.Http.Json;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Identity;

/// <summary>Every request made with an API key lands in its usage log (idt011); session requests do not.</summary>
[Collection("Integration")]
public sealed class ApiKeyUsageTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Each_key_request_is_recorded_with_its_route_and_status()
    {
        var user = factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(user, factory.ConnectionString, "alice@example.com", "alice");
        var pairing = await user.PostAsJsonAsync("/api/v1/identity/devices", new { name = "HOMELAB", platform = "windows", form = "desktop" });
        var key = (await pairing.Content.ReadFromJsonAsync<Envelope<Registration>>())!.Data.Key;

        var device = factory.CreateClient();
        device.DefaultRequestHeaders.Add("X-Api-Key", key);
        device.DefaultRequestHeaders.UserAgent.ParseAdd("pandora-tests/1.0");
        Assert.Equal(HttpStatusCode.OK, (await device.GetAsync("/api/v1/identity/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await device.GetAsync("/api/v1/goals")).StatusCode);
        await user.GetAsync("/api/v1/goals"); // a session: not recorded

        var rows = await WaitForRowsAsync(expected: 2);

        Assert.Equal(
            [("GET", "/api/v{version:apiVersion}/identity/me", 200), ("GET", "/api/v{version:apiVersion}/goals", 403)],
            rows.Select(r => (r.Method, r.Operation, r.Status)));
        Assert.All(rows, r => Assert.Equal("pandora-tests/1.0", r.UserAgent));
    }

    // The row is written after the response is sent, so it may land a moment later.
    private async Task<List<Row>> WaitForRowsAsync(int expected)
    {
        for (var attempt = 0; ; attempt++)
        {
            var rows = await ReadRowsAsync();
            if (rows.Count >= expected || attempt == 50) return rows;
            await Task.Delay(100);
        }
    }

    private async Task<List<Row>> ReadRowsAsync()
    {
        await using var conn = new NpgsqlConnection(factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT method, operation, status, user_agent FROM identity.idt011_api_key_request ORDER BY occurred_at", conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        var rows = new List<Row>();
        while (await reader.ReadAsync())
            rows.Add(new Row(reader.GetString(0), reader.GetString(1), reader.GetInt16(2), reader.IsDBNull(3) ? null : reader.GetString(3)));
        return rows;
    }

    private sealed record Row(string Method, string Operation, int Status, string? UserAgent);
    private sealed record Envelope<T>(T Data);
    private sealed record Registration(string Key);
}
