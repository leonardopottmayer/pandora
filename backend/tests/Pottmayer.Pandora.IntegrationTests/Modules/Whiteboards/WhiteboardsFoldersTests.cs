using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Whiteboards;

/// <summary>Folders of boards against the real schema: nesting, moving, and deleting without losing boards.</summary>
[Collection("Integration")]
public sealed class WhiteboardsFoldersTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string Url = "/api/v1/whiteboards";
    private readonly HttpClient _client = factory.CreateClient();

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_client, factory.ConnectionString, "wb-folders@example.com", "wb-folders");
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Boards_go_in_nested_folders_and_a_deleted_folder_hands_its_content_to_its_parent()
    {
        var work = await PostAsync<Folder>($"{Url}/folders", new { name = "Work" });
        var client = await PostAsync<Folder>($"{Url}/folders", new { name = "Client", parentId = work.Id });
        var board = await PostAsync<Board>($"{Url}/boards", new { name = "Plan", folderId = client.Id });
        Assert.Equal(client.Id, board.FolderId);

        // Not into itself or below itself.
        var cycle = await _client.PutAsJsonAsync($"{Url}/folders/{work.Id}/parent", new { parentId = client.Id });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycle.StatusCode);

        var other = await PostAsync<Board>($"{Url}/boards", new { name = "Loose" });
        Assert.Null(other.FolderId);
        (await _client.PutAsJsonAsync($"{Url}/boards/{other.Id}/folder", new { folderId = work.Id })).EnsureSuccessStatusCode();
        (await _client.PutAsJsonAsync($"{Url}/folders/{client.Id}", new { name = "Client X" })).EnsureSuccessStatusCode();

        (await _client.DeleteAsync($"{Url}/folders/{work.Id}")).EnsureSuccessStatusCode();
        var folders = await GetAsync<Folder[]>($"{Url}/folders");
        var left = Assert.Single(folders);
        Assert.Equal(("Client X", (Guid?)null), (left.Name, left.ParentId));
        var boards = await GetAsync<Board[]>($"{Url}/boards");
        Assert.Equal(client.Id, boards.Single(b => b.Name == "Plan").FolderId);
        Assert.Null(boards.Single(b => b.Name == "Loose").FolderId);

        // Someone else's folder does not exist for this user.
        var missing = await _client.PostAsJsonAsync($"{Url}/boards", new { name = "X", folderId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record Folder(Guid Id, Guid? ParentId, string Name);
    private sealed record Board(Guid Id, string Name, Guid? FolderId);
}
