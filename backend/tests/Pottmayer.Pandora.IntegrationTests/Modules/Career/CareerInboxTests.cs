using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pottmayer.Pandora.IntegrationTests.Support;
using Pottmayer.Pandora.Modules.Assistant.Abstractions.Text;
using Pottmayer.Pandora.Modules.Career.Application.Commands.CreateLogDraft;
using Pottmayer.Pandora.Modules.Career.Application.Commands.RunImport;
using Pottmayer.Tars.Core.Mediator.Abstractions;
using Pottmayer.Tars.Core.Primitives.Outcomes;
using Xunit;

namespace Pottmayer.Pandora.IntegrationTests.Modules.Career;

/// <summary>
/// Covers the Career import and inbox (spec §7): an import read by a fake AI into drafts with match suggestions,
/// progress in the bell, approve all in order, merge that only fills empty fields, a rejected parent, a failed
/// read, a file import, and the Assistant's log draft.
/// </summary>
[Collection("Integration")]
public sealed class CareerInboxTests : IAsyncLifetime
{
    private const string Url = "/api/v1/career";

    private const string Resume = """
        {
          "companies": [{ "ref": "c1", "name": "ACME Ltda.", "website": "https://acme.example" },
                        { "ref": "c2", "name": "Globex", "location": "Remote" }],
          "positions": [{ "ref": "p1", "companyRef": "c1", "title": "Developer", "employmentType": "clt",
                          "startDate": "2019-06", "endDate": "2020-12-31", "summary": "Backend work", "technologies": ["dotnet"] },
                        { "ref": "p2", "companyRef": "c2", "title": "Senior Developer", "employmentType": "pj",
                          "startDate": "2021-01-01", "technologies": ["dotnet", "Postgres"] }],
          "projects": [{ "ref": "j1", "positionRef": "p2", "name": "Billing", "technologies": ["Kafka"] }],
          "credentials": [{ "kind": "education", "title": "BSc Computer Science", "institution": "UFSC" }]
        }
        """;

    private readonly PandoraWebApplicationFactory _factory;
    private readonly WebApplicationFactory<Program> _host;
    private readonly HttpClient _client;
    private readonly FakeAi _ai = new();

    public CareerInboxTests(PandoraWebApplicationFactory factory)
    {
        _factory = factory;
        _host = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddSingleton<ITextCompletion>(_ai);
            s.AddSingleton<IFileReading>(_ai);
        }));
        _client = _host.CreateClient();
    }

    public Task InitializeAsync() => _factory.ResetDatabaseAsync();
    public async Task DisposeAsync() { _client.Dispose(); await _host.DisposeAsync(); }

    [Fact]
    public async Task A_text_import_becomes_drafts_that_approved_fill_the_base_without_duplicates()
    {
        await AuthAsync("inbox1");
        var acme = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var dotnet = await PostAsync<IdNode>($"{Url}/technologies", new { name = ".NET", category = "framework" });
        var dev = await PostAsync<IdNode>($"{Url}/positions", new
        {
            companyId = acme.Id, title = "Developer", employmentType = "clt", startDate = "2019-03-01", endDate = "2020-12-31",
        });

        _ai.Reply = Result<string>.Success(Resume);
        var import = await PostAsync<ImportNode>($"{Url}/imports/text", new { text = "Ana Lima — resume…" });
        Assert.Equal("queued", import.Status);
        Assert.True(await RunJobAsync());
        Assert.Equal("Ana Lima — resume…", _ai.LastText);

        var drafts = await GetAsync<List<DraftNode>>($"{Url}/drafts?importId={import.Id}");
        Assert.Equal(6, drafts.Count);
        Assert.Equal(acme.Id, drafts.Single(d => d.Ref == "c1").MatchId);
        Assert.Equal(dev.Id, drafts.Single(d => d.Ref == "p1").MatchId);
        Assert.Null(drafts.Single(d => d.Ref == "c2").MatchId);
        Assert.Equal("read", (await GetAsync<List<ImportNode>>($"{Url}/imports")).Single().Status);

        // The bell followed the process to its end.
        var bell = await GetAsync<BellPage>("/api/v1/channels/app-notifications");
        var process = Assert.Single(bell.Items, n => n.ProcessKey == $"career.import:{import.Id}");
        Assert.Equal("done", process.State);
        Assert.Equal($"/carreira/caixa?import={import.Id}", process.Link);

        // Merging fills only what is empty: Acme keeps its name and gains the website.
        await PostAsync<DraftNode>($"{Url}/drafts/{drafts.Single(d => d.Ref == "c1").Id}/merge", new { });
        await PostAsync<DraftNode>($"{Url}/drafts/{drafts.Single(d => d.Ref == "p1").Id}/merge", new { });
        var companies = await GetAsync<List<CompanyNode>>($"{Url}/companies");
        Assert.Equal("Acme", companies.Single().Name);
        Assert.Equal("https://acme.example", companies.Single().Website);

        // Approve all: Globex, its position and project, the credential; dotnet is the user's .NET.
        var approved = await PostAsync<List<DraftNode>>($"{Url}/drafts/approve-import/{import.Id}", new { });
        Assert.All(approved, d => Assert.NotEqual("pending", d.Status));
        Assert.Equal(2, (await GetAsync<List<CompanyNode>>($"{Url}/companies")).Count);
        var positions = await GetAsync<List<PositionNode>>($"{Url}/positions");
        Assert.Equal(2, positions.Count);
        Assert.Contains(dotnet.Id, positions.Single(p => p.Id == dev.Id).TechnologyIds);
        var senior = positions.Single(p => p.Id != dev.Id);
        Assert.Contains(dotnet.Id, senior.TechnologyIds);
        var billing = Assert.Single(await GetAsync<List<ProjectNode>>($"{Url}/projects"));
        Assert.Equal(senior.Id, billing.PositionId);
        Assert.Single(await GetAsync<List<IdNode>>($"{Url}/credentials"));
        var technologies = await GetAsync<List<NamedNode>>($"{Url}/technologies");
        Assert.Equal([".NET", "Kafka", "Postgres"], technologies.Select(t => t.Name).Order());
        Assert.Empty(await GetAsync<List<DraftNode>>($"{Url}/drafts"));
    }

    [Fact]
    public async Task A_child_of_a_rejected_parent_waits_for_an_existing_one_to_be_picked()
    {
        await AuthAsync("inbox2");
        _ai.Reply = Result<string>.Success(Resume);
        var import = await PostAsync<ImportNode>($"{Url}/imports/text", new { text = "resume" });
        await RunJobAsync();
        var drafts = await GetAsync<List<DraftNode>>($"{Url}/drafts?importId={import.Id}");

        await PostAsync<DraftNode>($"{Url}/drafts/{drafts.Single(d => d.Ref == "c2").Id}/reject", new { });
        var p2 = drafts.Single(d => d.Ref == "p2");
        var refused = await _client.PostAsync($"{Url}/drafts/{p2.Id}/approve", null);
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);

        // Approving a child approves its pending parent first.
        var p1 = await PostAsync<DraftNode>($"{Url}/drafts/{drafts.Single(d => d.Ref == "p1").Id}/approve", new { });
        Assert.Equal("approved", p1.Status);
        Assert.Equal("approved", (await GetAsync<List<DraftNode>>($"{Url}/drafts?importId={import.Id}")).Single(d => d.Ref == "c1").Status);

        var other = await PostAsync<IdNode>($"{Url}/companies", new { name = "Initech" });
        var payload = JsonSerializer.Deserialize<Dictionary<string, object?>>(p2.Payload.GetRawText())!;
        payload["companyId"] = other.Id;
        var edited = await _client.PutAsJsonAsync($"{Url}/drafts/{p2.Id}", payload);
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var done = await PostAsync<DraftNode>($"{Url}/drafts/{p2.Id}/approve", new { });
        Assert.Equal("approved", done.Status);
        Assert.Contains(await GetAsync<List<PositionNode>>($"{Url}/positions"), p => p.Id == done.ResultId && p.CompanyId == other.Id);

        // A closed draft stays closed.
        Assert.Equal(HttpStatusCode.Conflict, (await _client.PostAsync($"{Url}/drafts/{p2.Id}/reject", null)).StatusCode);
    }

    [Fact]
    public async Task An_answer_that_cannot_be_read_fails_the_import_and_creates_nothing()
    {
        await AuthAsync("inbox3");
        _ai.Reply = Result<string>.Success("Sorry, I cannot help with that.");
        var import = await PostAsync<ImportNode>($"{Url}/imports/text", new { text = "resume" });
        await RunJobAsync();

        var stored = (await GetAsync<List<ImportNode>>($"{Url}/imports")).Single();
        Assert.Equal("failed", stored.Status);
        Assert.NotNull(stored.Error);
        Assert.Empty(await GetAsync<List<DraftNode>>($"{Url}/drafts?importId={import.Id}"));
        var bell = await GetAsync<BellPage>("/api/v1/channels/app-notifications");
        Assert.Equal("failed", Assert.Single(bell.Items, n => n.ProcessKey == $"career.import:{import.Id}").State);

        Assert.False(await RunJobAsync());
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync($"{Url}/imports/text", new { text = " " })).StatusCode);
    }

    [Fact]
    public async Task A_resume_file_goes_to_the_library_and_is_read_from_there()
    {
        await AuthAsync("inbox4");
        _ai.Reply = Result<string>.Success(Resume);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent([0x25, 0x50, 0x44, 0x46, 0x2D, 1, 2, 3]);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "file", "resume.pdf");
        var response = await _client.PostAsync($"{Url}/imports/file", form);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var import = (await response.Content.ReadFromJsonAsync<Envelope<ImportNode>>())!.Data;
        Assert.NotNull(import.LibraryFileId);

        await RunJobAsync();
        Assert.Equal("application/pdf", _ai.LastContentType);
        Assert.Equal(6, (await GetAsync<List<DraftNode>>($"{Url}/drafts?importId={import.Id}")).Count);

        using var text = new MultipartFormDataContent();
        var doc = new ByteArrayContent([1, 2, 3]);
        doc.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        text.Add(doc, "file", "resume.csv");
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsync($"{Url}/imports/file", text)).StatusCode);
    }

    [Fact]
    public async Task The_assistant_leaves_a_log_draft_that_approved_becomes_an_entry()
    {
        await AuthAsync("inbox5");
        var me = (await _client.GetFromJsonAsync<Envelope<IdNode>>("/api/v1/identity/me"))!.Data;
        var acme = await PostAsync<IdNode>($"{Url}/companies", new { name = "Acme" });
        var dev = await PostAsync<IdNode>($"{Url}/positions", new { companyId = acme.Id, title = "Developer", employmentType = "clt", startDate = "2020-01-01" });
        var billing = await PostAsync<IdNode>($"{Url}/projects", new { positionId = dev.Id, name = "Billing" });

        using (var scope = _factory.Services.CreateScope())
        {
            var created = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new CreateLogDraftCommand(new CreateLogDraftInput(
                me.Id, "Replaced the queue with an outbox", "decision", new DateOnly(2026, 12, 1), billing.Id, ["Outbox"])));
            Assert.True(created.IsSuccess);
        }

        var draft = Assert.Single(await GetAsync<List<DraftNode>>($"{Url}/drafts"));
        Assert.Equal("log-entry", draft.Kind);
        Assert.Equal("assistant", draft.Origin);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.PostAsJsonAsync($"{Url}/drafts/{draft.Id}/merge", new { targetId = billing.Id })).StatusCode);

        await PostAsync<DraftNode>($"{Url}/drafts/{draft.Id}/approve", new { });
        var entry = Assert.Single(await GetAsync<List<LogEntryNode>>($"{Url}/log-entries"));
        Assert.Equal(billing.Id, entry.ProjectId);
        Assert.Equal(dev.Id, entry.PositionId);
        Assert.Single(entry.TechnologyIds);
    }

    private async Task<bool> RunJobAsync()
    {
        using var scope = _host.Services.CreateScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunImportCommand());
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private async Task AuthAsync(string username) =>
        await IdentityHelper.AuthenticateAsync(_client, _factory.ConnectionString, $"{username}@example.com", username);

    private async Task<T> PostAsync<T>(string url, object body)
    {
        var response = await _client.PostAsJsonAsync(url, body);
        Assert.True(response.IsSuccessStatusCode, $"POST {url}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<Envelope<T>>())!.Data;
    }

    private async Task<T> GetAsync<T>(string url) => (await _client.GetFromJsonAsync<Envelope<T>>(url))!.Data;

    private sealed record Envelope<T>(T Data);
    private sealed record IdNode(Guid Id);
    private sealed record NamedNode(Guid Id, string Name);
    private sealed record CompanyNode(Guid Id, string Name, string? Website);
    private sealed record PositionNode(Guid Id, Guid CompanyId, List<Guid> TechnologyIds);
    private sealed record ProjectNode(Guid Id, Guid? PositionId);
    private sealed record LogEntryNode(Guid Id, Guid? PositionId, Guid? ProjectId, List<Guid> TechnologyIds);
    private sealed record ImportNode(Guid Id, string Status, string? Error, Guid? LibraryFileId);
    private sealed record DraftNode(Guid Id, string Kind, JsonElement Payload, string? Ref, string Origin, Guid? MatchId, string Status, Guid? ResultId);
    private sealed record BellNode(string? ProcessKey, string? State, string? Link);
    private sealed record BellPage(List<BellNode> Items, int Unread);

    private sealed class FakeAi : ITextCompletion, IFileReading
    {
        public Result<string> Reply { get; set; } = Result<string>.Success("{}");
        public string? LastText { get; private set; }
        public string? LastContentType { get; private set; }

        public Task<Result<string>> CompleteAsync(Guid userId, string instruction, string text, CancellationToken ct = default)
        {
            LastText = text;
            return Task.FromResult(Reply);
        }

        public Task<Result<string>> ReadAsync(Guid userId, string instruction, string contentType, byte[] content, CancellationToken ct = default)
        {
            LastContentType = contentType;
            return Task.FromResult(Reply);
        }
    }
}
