using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using OtpNet;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Identity;

/// <summary>
/// Passkeys against the real Host and database, with <see cref="FakePasskeyEngine"/> in place of the device: adding
/// one asks the password, signing in with one returns tokens and skips MFA, refusals read the same, removing asks
/// the password, and each change sends a security e-mail.
/// </summary>
[Collection("Integration")]
public sealed class PasskeysTests : IAsyncLifetime
{
    private const string PasskeysUrl = "/api/v1/identity/passkeys";
    private const string SignInOptionsUrl = "/api/v1/identity/auth/passkey/options";
    private const string SignInUrl = "/api/v1/identity/auth/passkey";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly ChannelsProbe _notifications;

    public PasskeysTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _notifications = new ChannelsProbe(factory.ConnectionString);
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Adding_a_passkey_asks_the_password_and_sends_a_security_email()
    {
        var alice = await SignedInAsync("alice");

        var wrong = await alice.PostAsJsonAsync($"{PasskeysUrl}/registration/options", new { password = "not-the-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        await AddPasskeyAsync(alice, "cred-alice", "  iPhone  ");

        var list = await ReadDataAsync(await alice.GetAsync(PasskeysUrl));
        var passkey = Assert.Single(list.EnumerateArray());
        Assert.Equal("iPhone", passkey.GetProperty("name").GetString());
        Assert.True(passkey.GetProperty("backedUp").GetBoolean());

        await _factory.DrainOutboxAsync();
        await _notifications.WaitForTemplateAsync("alice@example.com", "passkey-added");
    }

    [Fact]
    public async Task A_passkey_signs_in_without_the_mfa_challenge()
    {
        var bob = await SignedInAsync("bob");
        await EnableMfaAsync(bob);
        await AddPasskeyAsync(bob, "cred-bob", "Bitwarden");

        var anon = _factory.CreateClient();
        var signIn = await SignInAsync(anon, new { rawId = Id("cred-bob"), signCount = 0 });
        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        var tokens = await IdentityHelper.ReadTokensAsync(signIn);
        Assert.False(string.IsNullOrWhiteSpace(tokens.AccessToken));

        // The tokens are bob's and work.
        anon.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var passkeys = await ReadDataAsync(await anon.GetAsync(PasskeysUrl));
        Assert.NotNull(Assert.Single(passkeys.EnumerateArray()).GetProperty("lastUsedAt").GetString());
    }

    [Fact]
    public async Task Refused_passkeys_all_read_the_same()
    {
        var carol = await SignedInAsync("carol");
        await AddPasskeyAsync(carol, "cred-carol", "Phone");
        var dave = await SignedInAsync("dave");
        await AddPasskeyAsync(dave, "cred-dave", "Phone");

        var anon = _factory.CreateClient();
        object[] refused =
        [
            new { rawId = Id("never-registered") },                                    // unknown credential
            new { rawId = Id("cred-carol"), userHandle = await HandleOfAsync(dave) },  // another user's handle
            new { rawId = Id("cred-carol"), refuse = true },                           // the engine refuses
        ];

        foreach (var response in refused)
        {
            var signIn = await SignInAsync(anon, response);
            Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
            Assert.Contains("Identity.InvalidCredentials", await signIn.Content.ReadAsStringAsync());
        }

        // A ceremony is used once, whatever the outcome.
        var options = await ReadDataAsync(await anon.PostAsync(SignInOptionsUrl, null));
        var ceremonyId = options.GetProperty("ceremonyId").GetString();
        var first = await anon.PostAsJsonAsync(SignInUrl, new { ceremonyId, response = new { rawId = Id("cred-carol") } });
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var again = await anon.PostAsJsonAsync(SignInUrl, new { ceremonyId, response = new { rawId = Id("cred-carol") } });
        Assert.Equal(HttpStatusCode.Unauthorized, again.StatusCode);
    }

    [Fact]
    public async Task The_same_passkey_cannot_be_added_twice()
    {
        var erin = await SignedInAsync("erin");
        await AddPasskeyAsync(erin, "cred-erin", "Phone");

        var options = await ReadDataAsync(await erin.PostAsJsonAsync($"{PasskeysUrl}/registration/options",
            new { password = IdentityHelper.DefaultPassword }));
        // The browser is told which passkeys the user already has.
        Assert.Equal(Id("cred-erin"), options.GetProperty("options").GetProperty("excludeCredentials")[0].GetProperty("id").GetString());

        var twice = await erin.PostAsJsonAsync($"{PasskeysUrl}/registration", new
        {
            ceremonyId = options.GetProperty("ceremonyId").GetString(),
            response = new { rawId = Id("cred-erin") },
            name = "Again"
        });
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
    }

    [Fact]
    public async Task Renaming_and_removing_a_passkey()
    {
        var frank = await SignedInAsync("frank");
        var id = await AddPasskeyAsync(frank, "cred-frank", "Phone");

        var renamed = await frank.PatchAsJsonAsync($"{PasskeysUrl}/{id}", new { name = "Pixel" });
        Assert.Equal("Pixel", (await ReadDataAsync(renamed)).GetProperty("name").GetString());

        var wrong = await DeleteAsync(frank, id, "not-the-password");
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        // Another user can't touch it.
        var grace = await SignedInAsync("grace");
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(grace, id, IdentityHelper.DefaultPassword)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await DeleteAsync(frank, id, IdentityHelper.DefaultPassword)).StatusCode);
        Assert.Empty((await ReadDataAsync(await frank.GetAsync(PasskeysUrl))).EnumerateArray());

        // The removed passkey no longer signs in.
        var signIn = await SignInAsync(_factory.CreateClient(), new { rawId = Id("cred-frank") });
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);

        await _factory.DrainOutboxAsync();
        await _notifications.WaitForTemplateAsync("frank@example.com", "passkey-removed");
    }

    private async Task<HttpClient> SignedInAsync(string username)
    {
        var client = _factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(client, _factory.ConnectionString, $"{username}@example.com", username);
        return client;
    }

    private static async Task<Guid> AddPasskeyAsync(HttpClient client, string credential, string name)
    {
        var options = await ReadDataAsync(await client.PostAsJsonAsync($"{PasskeysUrl}/registration/options",
            new { password = IdentityHelper.DefaultPassword }));

        var added = await client.PostAsJsonAsync($"{PasskeysUrl}/registration", new
        {
            ceremonyId = options.GetProperty("ceremonyId").GetString(),
            response = new { rawId = Id(credential) },
            name
        });
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        return (await ReadDataAsync(added)).GetProperty("id").GetGuid();
    }

    private static async Task<HttpResponseMessage> SignInAsync(HttpClient client, object response)
    {
        var options = await ReadDataAsync(await client.PostAsync(SignInOptionsUrl, null));
        return await client.PostAsJsonAsync(SignInUrl, new { ceremonyId = options.GetProperty("ceremonyId").GetString(), response });
    }

    /// <summary>The user handle the registration options carry: the user id's bytes.</summary>
    private static async Task<string> HandleOfAsync(HttpClient client)
    {
        var options = await ReadDataAsync(await client.PostAsJsonAsync($"{PasskeysUrl}/registration/options",
            new { password = IdentityHelper.DefaultPassword }));
        return options.GetProperty("options").GetProperty("user").GetProperty("id").GetString()!;
    }

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid id, string password) =>
        client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, $"{PasskeysUrl}/{id}")
        {
            Content = JsonContent.Create(new { password })
        });

    private static async Task EnableMfaAsync(HttpClient client)
    {
        var setup = await ReadDataAsync(await client.PostAsync("/api/v1/identity/mfa/setup", null));
        var totp = new Totp(Base32Encoding.ToBytes(setup.GetProperty("secret").GetString()!));
        var enable = await client.PostAsJsonAsync("/api/v1/identity/mfa/enable", new { code = totp.ComputeTotp() });
        Assert.Equal(HttpStatusCode.OK, enable.StatusCode);
    }

    private static string Id(string credential) => FakePasskeyEngine.Base64Url(System.Text.Encoding.UTF8.GetBytes(credential));

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body).RootElement.GetProperty("data").Clone();
    }
}
