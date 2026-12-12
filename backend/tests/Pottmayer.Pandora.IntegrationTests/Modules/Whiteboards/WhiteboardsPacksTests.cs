using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Whiteboards.Application.SystemPacks;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>The packs a user sees: the free system packs and their items, with their catalog data.</summary>
[Collection("Integration")]
public sealed class WhiteboardsPacksTests : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards/packs";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public WhiteboardsPacksTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _factory.ResetDatabaseAsync();
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<SystemPackSync>().RunAsync(SystemPackFiles.Load(), CancellationToken.None);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task A_user_lists_the_free_packs_and_their_items()
    {
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, "wb-packs@example.com", "wb-packs");

        var packs = (await _client.GetFromJsonAsync<Envelope<List<PackNode>>>(Url))!.Data;
        Assert.Equal(23, packs.Count);
        Assert.All(packs, p => Assert.False(p.IsOwn));

        var uml = packs.Single(p => p.Key == "uml");
        var items = (await _client.GetFromJsonAsync<Envelope<List<ItemNode>>>($"{Url}/{uml.Id}/items"))!.Data;
        Assert.Equal(("shape", "class"), (items[0].Kind, items[0].Key));
        Assert.True(items[0].Data.GetProperty("w").GetInt32() > 0);

        var logos = packs.Single(p => p.Key == "simple-icons");
        var logo = (await _client.GetFromJsonAsync<Envelope<List<ItemNode>>>($"{Url}/{logos.Id}/items"))!.Data[0];
        Assert.StartsWith("#", logo.Data.GetProperty("color").GetString());

        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Url}/{Guid.NewGuid()}/items")).StatusCode);
    }

    private sealed record Envelope<T>(T Data);
    private sealed record PackNode(Guid Id, string Key, bool IsOwn);
    private sealed record ItemNode(string Kind, string Key, JsonElement Data);
}
