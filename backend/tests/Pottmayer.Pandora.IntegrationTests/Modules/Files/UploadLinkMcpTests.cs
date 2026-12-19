using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ModelContextProtocol.Client;
using Pottmayer.Pandora.IntegrationTests.Support;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Files;

/// <summary>
/// files_create_upload_link: an agent sends a file to the library over plain HTTP, once. Also the folder tools
/// (files_*_library_folder) and placing a file with files_update_library_file.
/// </summary>
[Collection("Integration")]
public sealed class UploadLinkMcpTests(PandoraWebApplicationFactory factory) : IAsyncLifetime
{
    private const string Library = "/api/v1/files/library";

    private readonly HttpClient _user = factory.CreateClient();
    private readonly List<McpClient> _clients = [];

    public async Task InitializeAsync()
    {
        await factory.ResetDatabaseAsync();
        await IdentityHelper.AuthenticateAsync(_user, factory.ConnectionString, "upload-agent@example.com", "upload-agent");
    }

    public async Task DisposeAsync()
    {
        foreach (var client in _clients)
            await client.DisposeAsync();
    }

    [Fact]
    public async Task A_link_takes_one_file_into_the_chosen_folder_without_sign_in_and_only_once()
    {
        var folder = await (await _user.PostAsJsonAsync($"{Library}/folders", new { name = "Receipts" })).Content.ReadFromJsonAsync<JsonElement>();
        var folderId = folder.GetProperty("data").GetProperty("id").GetGuid();
        var client = await ConnectAsync(await CreateKeyAsync());

        var link = (await client.CallToolAsync("files_create_upload_link", new Dictionary<string, object?> { ["folderId"] = folderId }))
            .StructuredContent!.Value;
        var url = new Uri(link.GetProperty("url").GetString()!);
        Assert.StartsWith($"{Library}/uploads/", url.AbsolutePath);

        var anonymous = factory.CreateClient();
        var first = await anonymous.PostAsync(url.PathAndQuery, Form("receipt.pdf", "%PDF-1.4 receipt"));
        var again = await anonymous.PostAsync(url.PathAndQuery, Form("receipt.pdf", "%PDF-1.4 receipt"));
        var unknown = await anonymous.PostAsync($"{Library}/uploads/not-a-token", Form("x.txt", "x"));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var file = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("receipt.pdf", file.GetProperty("name").GetString());
        Assert.Equal(folderId, file.GetProperty("folderId").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);

        var listed = (await _user.GetFromJsonAsync<JsonElement>($"{Library}?folderId={folderId}")).GetProperty("data").GetProperty("items");
        Assert.Single(listed.EnumerateArray());
    }

    [Fact]
    public async Task Folder_tools_build_the_tree_and_place_files_like_the_library_screen()
    {
        var client = await ConnectAsync(await CreateKeyAsync());
        async Task<JsonElement> Call(string tool, Dictionary<string, object?> args)
        {
            var result = await client.CallToolAsync(tool, args);
            Assert.NotEqual(true, result.IsError);
            return result.StructuredContent!.Value;
        }

        var documents = (await Call("files_create_library_folder", new() { ["name"] = "Documentos" })).GetProperty("id").GetGuid();
        var id = (await Call("files_create_library_folder", new() { ["name"] = "RG", ["parentId"] = documents })).GetProperty("id").GetGuid();
        Assert.Equal("Identidade", (await Call("files_rename_library_folder", new() { ["id"] = id, ["name"] = "Identidade" })).GetProperty("name").GetString());
        var moved = await Call("files_move_library_folder", new() { ["id"] = id, ["parentId"] = null });
        Assert.Equal(JsonValueKind.Null, moved.GetProperty("parentId").ValueKind);

        var upload = await _user.PostAsync(Library, Form("rg.pdf", "%PDF-1.4 rg"));
        var fileId = (await upload.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();
        var placed = await Call("files_update_library_file", new() { ["id"] = fileId, ["folderId"] = documents });
        Assert.Equal(documents, placed.GetProperty("folderId").GetGuid());

        var tree = await Call("files_list_library_folders", new());
        Assert.Equal(1, tree.GetProperty("folders").EnumerateArray().Single(f => f.GetProperty("id").GetGuid() == documents)
            .GetProperty("fileCount").GetInt32());

        // Deleting a folder moves what it holds up a level: the file lands in the root.
        await Call("files_delete_library_folder", new() { ["id"] = documents });
        var inRoot = await Call("files_list_library_files", new() { ["root"] = true });
        Assert.Equal(fileId, Assert.Single(inRoot.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
    }

    private static MultipartFormDataContent Form(string name, string text)
    {
        var bytes = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(text));
        bytes.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        return new MultipartFormDataContent { { bytes, "file", name } };
    }

    private async Task<string> CreateKeyAsync()
    {
        var response = await _user.PostAsJsonAsync("/api/v1/identity/api-keys",
            new { name = "Agent", kind = "agent", access = "full", permissions = Array.Empty<string>() });
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("data").GetProperty("secret").GetString()!;
    }

    private async Task<McpClient> ConnectAsync(string key)
    {
        var http = factory.CreateClient();
        var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri(http.BaseAddress!, "/api/mcp"),
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["X-Api-Key"] = key },
        }, http);
        var client = await McpClient.CreateAsync(transport);
        _clients.Add(client);
        return client;
    }
}
