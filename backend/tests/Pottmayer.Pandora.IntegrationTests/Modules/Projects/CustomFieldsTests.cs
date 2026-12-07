using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Projects;

/// <summary>
/// Covers the Projects J2 custom fields end to end: fields on a type with a default and a required one, values on
/// items (merge, clear), their history, and deleting a field.
/// </summary>
[Collection("Integration")]
public sealed class CustomFieldsTests : IAsyncLifetime
{
    private const string Url = "/api/v1/projects";
    private const string Process = $"{Url}/PAN/process";

    private readonly PandoraWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CustomFieldsTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Fields_on_a_type_give_items_defaults_required_values_and_history()
    {
        await AuthAsync("cf1");
        var taskType = await CreateProjectAsync();
        var outcome = await CreateFieldAsync("Outcome", "single-select", new
        {
            options = new[] { new { id = "go", label = "Go" }, new { id = "stop", label = "Stop" } },
        });
        var hours = await CreateFieldAsync("Timebox hours", "number", new { min = 1, max = 40 });

        var set = await _client.PutAsJsonAsync($"{Process}/types/{taskType}/fields", new object[]
        {
            new { fieldId = outcome.Id, isRequired = false, defaultValue = "go" },
            new { fieldId = hours.Id, isRequired = true, defaultValue = (object?)null },
        });
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);

        // The required field must come with the item; the other starts from its default.
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostItemAsync(taskType, null)).StatusCode);
        var created = await PostItemAsync(taskType, new Dictionary<Guid, object?> { [hours.Id] = 8 });
        Assert.True(created.IsSuccessStatusCode, await created.Content.ReadAsStringAsync());
        var item = (await created.Content.ReadFromJsonAsync<Envelope<ItemNode>>())!.Data;
        Assert.Equal("go", item.Custom.GetProperty(outcome.Id.ToString()).GetString());
        Assert.Equal(8, item.Custom.GetProperty(hours.Id.ToString()).GetInt32());

        // Only the keys given change; null clears; out of range is refused.
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await PutItemAsync(item, new Dictionary<Guid, object?> { [hours.Id] = 99 })).StatusCode);
        var updated = await PutItemAsync(item, new Dictionary<Guid, object?> { [outcome.Id] = null });
        Assert.True(updated.IsSuccessStatusCode, await updated.Content.ReadAsStringAsync());
        item = (await updated.Content.ReadFromJsonAsync<Envelope<ItemNode>>())!.Data;
        Assert.False(item.Custom.TryGetProperty(outcome.Id.ToString(), out _));
        Assert.Equal(8, item.Custom.GetProperty(hours.Id.ToString()).GetInt32());

        var history = (await _client.GetFromJsonAsync<Envelope<IReadOnlyList<RevisionNode>>>($"{Url}/items/{item.Key}/history"))!.Data;
        Assert.Contains(history, r => r.Changes.Any(c => c.Field == $"custom:{outcome.Id}" && c is { Old: "Go", New: null }));
        Assert.Contains(history, r => r.Changes.Any(c => c.Field == $"custom:{hours.Id}" && c is { Old: null, New: "8" }));

        // Deleting a field takes it off the type and out of every item.
        Assert.True((await _client.DeleteAsync($"{Process}/fields/{hours.Id}")).IsSuccessStatusCode);
        var after = (await _client.GetFromJsonAsync<Envelope<ItemNode>>($"{Url}/items/{item.Key}"))!.Data;
        Assert.False(after.Custom.TryGetProperty(hours.Id.ToString(), out _));
        var detail = (await _client.GetFromJsonAsync<Envelope<DetailNode>>($"{Url}/PAN"))!.Data;
        Assert.Equal([outcome.Id], detail.Fields.Select(f => f.Id));
        Assert.Equal([outcome.Id], detail.Types.Single(t => t.Id == taskType).Fields.Select(f => f.FieldId));
    }

    [Fact]
    public async Task Bad_names_configs_and_defaults_are_refused()
    {
        await AuthAsync("cf2");
        var taskType = await CreateProjectAsync();
        var outcome = await CreateFieldAsync("Outcome", "single-select", new { options = new[] { new { id = "go", label = "Go" } } });

        Assert.Equal(HttpStatusCode.Conflict,
            (await _client.PostAsJsonAsync($"{Process}/fields", new { name = "outcome", type = "text", config = new { } })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Process}/fields", new { name = "Choice", type = "single-select", config = new { } })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await _client.PostAsJsonAsync($"{Process}/fields", new { name = "Odd", type = "color", config = new { } })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await _client.PutAsJsonAsync($"{Process}/types/{taskType}/fields",
            new object[] { new { fieldId = outcome.Id, isRequired = false, defaultValue = "maybe" } })).StatusCode);

        var renamed = await _client.PutAsJsonAsync($"{Process}/fields/{outcome.Id}",
            new { name = "Result", config = new { options = new[] { new { id = "go", label = "Go on" } } } });
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal("Result", (await renamed.Content.ReadFromJsonAsync<Envelope<FieldNode>>())!.Data.Name);
    }

    private Task AuthAsync(string username) =>
        IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    /// <summary>A basic project; returns its Task type.</summary>
    private async Task<Guid> CreateProjectAsync()
    {
        var response = await _client.PostAsJsonAsync(Url, new { key = "PAN", name = "Pandora", template = "basic" });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var detail = (await _client.GetFromJsonAsync<Envelope<DetailNode>>($"{Url}/PAN"))!.Data;
        return detail.Types.Single(t => t.Name == "Task").Id;
    }

    private async Task<FieldNode> CreateFieldAsync(string name, string type, object config)
    {
        var response = await _client.PostAsJsonAsync($"{Process}/fields", new { name, type, config });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<Envelope<FieldNode>>())!.Data;
    }

    private Task<HttpResponseMessage> PostItemAsync(Guid typeId, Dictionary<Guid, object?>? custom) =>
        _client.PostAsJsonAsync($"{Url}/PAN/items", new { itemTypeId = typeId, title = "Spike", custom });

    private Task<HttpResponseMessage> PutItemAsync(ItemNode item, Dictionary<Guid, object?> custom) =>
        _client.PutAsJsonAsync($"{Url}/items/{item.Key}", new
        {
            version = item.Version, itemTypeId = item.ItemTypeId, stateId = item.StateId, title = "Spike", tags = Array.Empty<string>(), custom,
        });

    private sealed record Envelope<T>(T Data);
    private sealed record DetailNode(IReadOnlyList<TypeNode> Types, IReadOnlyList<FieldNode> Fields);
    private sealed record TypeNode(Guid Id, string Name, IReadOnlyList<TypeFieldNode> Fields);
    private sealed record TypeFieldNode(Guid FieldId);
    private sealed record FieldNode(Guid Id, string Name);
    private sealed record ItemNode(string Key, Guid ItemTypeId, Guid StateId, int Version, JsonElement Custom);
    private sealed record ChangeNode(string Field, string? Old, string? New);
    private sealed record RevisionNode(IReadOnlyList<ChangeNode> Changes);
}
