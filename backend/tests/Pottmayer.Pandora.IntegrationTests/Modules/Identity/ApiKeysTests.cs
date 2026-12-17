using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Tars.Security.Authorization.Abstractions;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Identity;

/// <summary>
/// API keys (docs/modules/identity/en/api-keys.md §12): a key never does more than its owner nor than it
/// lists, dies with expiry, revocation and rotation, stays out of key management, and logs its requests.
/// </summary>
[Collection("Integration")]
public sealed class ApiKeysTests : IAsyncLifetime
{
    private const string KeysUrl = "/api/v1/identity/api-keys";
    private const string GoalsUrl = "/api/v1/goals";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _user;

    public ApiKeysTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _user = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, _factory.ConnectionString, "alice@example.com", "alice");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_full_key_does_what_its_owner_does_and_a_listed_key_only_its_list()
    {
        var full = Client((await CreateAsync(access: "full")).Secret);
        var listed = Client((await CreateAsync(permissions: ["notes.pages.read"])).Secret);

        Assert.Equal(HttpStatusCode.OK, (await full.GetAsync(GoalsUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await listed.GetAsync(GoalsUrl)).StatusCode);
        Assert.Equal(["notes.pages.read"], (await MeAsync(listed)).Permissions);
    }

    [Fact]
    public async Task A_key_loses_a_permission_the_moment_its_owner_does()
    {
        var key = Client((await CreateAsync(permissions: ["goals.goals.read"])).Secret);
        Assert.Equal(HttpStatusCode.OK, (await key.GetAsync(GoalsUrl)).StatusCode);

        var userId = Guid.Parse((await MeAsync(_user)).Id);
        await ExecuteAsync("INSERT INTO admin.adm005_user_permission (user_id, pattern, effect) VALUES ($1, 'goals.*', 'deny')", userId);
        await _factory.Services.GetRequiredService<IPermissionChecker>().InvalidateAsync(userId.ToString());

        Assert.Equal(HttpStatusCode.Forbidden, (await key.GetAsync(GoalsUrl)).StatusCode);
    }

    [Fact]
    public async Task A_key_cannot_be_given_what_its_owner_lacks()
    {
        var userId = Guid.Parse((await MeAsync(_user)).Id);
        await ExecuteAsync("INSERT INTO admin.adm005_user_permission (user_id, pattern, effect) VALUES ($1, 'goals.*', 'deny')", userId);
        await _factory.Services.GetRequiredService<IPermissionChecker>().InvalidateAsync(userId.ToString());

        var response = await _user.PostAsJsonAsync(KeysUrl, NewKey(permissions: ["goals.goals.read"]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Identity.ApiKeyPermissionNotHeld", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Expired_revoked_and_rotated_away_secrets_fail()
    {
        var expiring = await CreateAsync(access: "full");
        await ExecuteAsync("UPDATE identity.idt010_api_key SET expires_at = now() - interval '1 minute' WHERE id = $1", expiring.Key.Id);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(expiring.Secret).GetAsync(GoalsUrl)).StatusCode);

        var revoked = await CreateAsync(access: "full");
        Assert.Equal(HttpStatusCode.OK, (await _user.DeleteAsync($"{KeysUrl}/{revoked.Key.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(revoked.Secret).GetAsync(GoalsUrl)).StatusCode);

        var rotated = await CreateAsync(access: "full");
        var rotation = await _user.PostAsync($"{KeysUrl}/{rotated.Key.Id}/rotate", null);
        var renewed = (await rotation.Content.ReadFromJsonAsync<Envelope<Created>>())!.Data;
        Assert.Equal(rotated.Key.Id, renewed.Key.Id);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(rotated.Secret).GetAsync(GoalsUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Client(renewed.Secret).GetAsync(GoalsUrl)).StatusCode);

        // Revoked keys leave the list.
        var list = (await _user.GetFromJsonAsync<Envelope<List<KeyData>>>(KeysUrl))!.Data;
        Assert.Equal([expiring.Key.Id, rotated.Key.Id], list.Select(k => k.Id).Order());
    }

    [Fact]
    public async Task A_key_never_manages_keys()
    {
        var key = Client((await CreateAsync(access: "full")).Secret);

        Assert.Equal(HttpStatusCode.Unauthorized, (await key.GetAsync(KeysUrl)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await key.PostAsJsonAsync(KeysUrl, NewKey(access: "full"))).StatusCode);
    }

    [Fact]
    public async Task Editing_changes_what_the_key_may_do()
    {
        var created = await CreateAsync(permissions: ["notes.pages.read"]);
        var key = Client(created.Secret);
        Assert.Equal(HttpStatusCode.Forbidden, (await key.GetAsync(GoalsUrl)).StatusCode);

        var edit = await _user.PatchAsJsonAsync($"{KeysUrl}/{created.Key.Id}",
            new { name = "Renamed", access = "listed", permissions = new[] { "goals.goals.read" } });
        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await key.GetAsync(GoalsUrl)).StatusCode);
        Assert.Equal("Renamed", (await edit.Content.ReadFromJsonAsync<Envelope<KeyData>>())!.Data.Name);
    }

    [Fact]
    public async Task The_usage_log_pages_newest_first_and_filters_denials()
    {
        var created = await CreateAsync(permissions: ["notes.pages.read"]);
        var key = Client(created.Secret);
        await key.GetAsync("/api/v1/identity/me");
        await key.GetAsync(GoalsUrl);

        var all = await WaitForRequestsAsync(created.Key.Id, expected: 2);
        Assert.Equal([403, 200], all.Select(r => r.Status));

        var denied = (await _user.GetFromJsonAsync<Envelope<List<RequestData>>>($"{KeysUrl}/{created.Key.Id}/requests?status=denied"))!.Data;
        Assert.Equal("/api/v{version:apiVersion}/goals", Assert.Single(denied).Operation);

        var before = Uri.EscapeDataString(all[0].OccurredAt.ToString("O"));
        var older = (await _user.GetFromJsonAsync<Envelope<List<RequestData>>>($"{KeysUrl}/{created.Key.Id}/requests?before={before}"))!.Data;
        Assert.Equal([200], older.Select(r => r.Status));
    }

    [Fact]
    public async Task Another_users_key_is_not_found()
    {
        var alices = await CreateAsync(access: "full");

        var bob = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(bob, _factory.ConnectionString, "bob@example.com", "bob");

        Assert.Equal(HttpStatusCode.NotFound, (await bob.DeleteAsync($"{KeysUrl}/{alices.Key.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"{KeysUrl}/{alices.Key.Id}/requests")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.PostAsync($"{KeysUrl}/{alices.Key.Id}/rotate", null)).StatusCode);
    }

    private static object NewKey(string access = "listed", string[]? permissions = null) =>
        new { name = "Agent", kind = "agent", access, permissions = permissions ?? Array.Empty<string>() };

    private async Task<Created> CreateAsync(string access = "listed", string[]? permissions = null)
    {
        var response = await _user.PostAsJsonAsync(KeysUrl, NewKey(access, permissions));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var created = (await response.Content.ReadFromJsonAsync<Envelope<Created>>())!.Data;
        Assert.StartsWith("pdk_", created.Secret);
        return created;
    }

    private HttpClient Client(string secret)
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", secret);
        return client;
    }

    private static async Task<Me> MeAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<Envelope<Me>>("/api/v1/identity/me"))!.Data;

    // Rows are written after the response is sent, so they may land a moment later.
    private async Task<List<RequestData>> WaitForRequestsAsync(Guid keyId, int expected)
    {
        for (var attempt = 0; ; attempt++)
        {
            var rows = (await _user.GetFromJsonAsync<Envelope<List<RequestData>>>($"{KeysUrl}/{keyId}/requests"))!.Data;
            if (rows.Count >= expected || attempt == 50) return rows;
            await Task.Delay(100);
        }
    }

    private async Task ExecuteAsync(string sql, params object[] args)
    {
        await using var conn = new NpgsqlConnection(_factory.ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, conn);
        foreach (var arg in args)
            cmd.Parameters.AddWithValue(arg);
        await cmd.ExecuteNonQueryAsync();
    }

    private sealed record Envelope<T>(T Data);
    private sealed record Me(string Id, string[] Permissions);
    private sealed record KeyData(Guid Id, string Name, string Kind, string Access, string[] Permissions);
    private sealed record Created(KeyData Key, string Secret);
    private sealed record RequestData(string Method, string Operation, int Status, DateTimeOffset OccurredAt);
}
