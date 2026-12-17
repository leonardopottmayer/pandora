using System.Net;
using System.Net.Http.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Host;

/// <summary>A signed-in write sent with an Idempotency-Key runs once; a retry gets the first answer.</summary>
[Collection("Integration")]
public sealed class IdempotencyTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string Tags = "/api/v1/finances/tags";

    public Task InitializeAsync() => factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_retry_with_the_same_key_replays_the_first_answer()
    {
        var client = await SignedInAsync();

        var first = await PostAsync(client, "key-1", new { name = "Travel" });
        var retry = await PostAsync(client, "key-1", new { name = "Travel" });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        // Without the key the second create would be a 409 (the tag exists); the replay is the first 200.
        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
        Assert.Equal("true", retry.Headers.GetValues("Idempotent-Replayed").Single());
        Assert.Equal(await first.Content.ReadAsStringAsync(), await retry.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_same_key_on_another_body_is_refused()
    {
        var client = await SignedInAsync();

        await PostAsync(client, "key-2", new { name = "Travel" });
        var reused = await PostAsync(client, "key-2", new { name = "Food" });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, reused.StatusCode);
    }

    [Fact]
    public async Task Without_the_key_nothing_changes()
    {
        var client = await SignedInAsync();

        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(Tags, new { name = "Travel" })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync(Tags, new { name = "Travel" })).StatusCode);
    }

    private async Task<HttpClient> SignedInAsync()
    {
        var client = factory.CreateClient();
        await IdentityHelper.AuthenticateAsync(client, factory.ConnectionString, "alice@example.com", "alice");
        return client;
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string key, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Tags) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }
}
